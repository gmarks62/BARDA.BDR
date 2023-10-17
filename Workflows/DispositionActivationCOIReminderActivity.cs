using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Client;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Web;

namespace DispositionActivationCOIReminder
{
    public class DispositionActivationCOIReminderActivity : CodeActivity
    {
        protected override void Execute(CodeActivityContext executionContext)
        {
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                tracer.Trace("Starting DispositionActivationCOIReminder");
                // Entity: WorkflowStep
                //
                Entity entity = service.Retrieve(context.PrimaryEntityName, context.PrimaryEntityId,
                   new ColumnSet(new string[] { "av_submissionid" }));
                tracer.Trace("Current record fetched. SubmissionID: {0}", entity.GetAttributeValue<EntityReference>("av_submissionid").Id);
                // 5261
                StringBuilder sb = new StringBuilder();
                string userId = "";
                string coiId = "";
                string dispositionId = "\"dispositionId\":\"" + context.PrimaryEntityId.ToString() + "\"}";
                FilterExpression filterRoles = new FilterExpression();
                filterRoles.AddCondition("av_workflowstepid", ConditionOperator.Equal, context.PrimaryEntityId);
                List<Entity> rolesList = FetchMultipleRecords("avtex_submissionassignmenttype_m2m_workflowst", filterRoles,
                    new ColumnSet(new string[] { "av_assignmenttypeid" }), service);
                tracer.Trace("Roles found for disposition {0} = {1}", context.PrimaryEntityId, rolesList.Count);
                foreach (var singleRole in rolesList)
                {
                    tracer.Trace("Processing Assignment Type: {0}", singleRole.GetAttributeValue<Guid>("av_assignmenttypeid"));
                    FilterExpression filterPersona = new FilterExpression();
                    filterPersona.AddCondition("av_assignmenttypeid", ConditionOperator.Equal, singleRole.GetAttributeValue<Guid>("av_assignmenttypeid"));
                    filterPersona.AddCondition("av_submissionid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("av_submissionid").Id);
                    List<Entity> personaList = FetchMultipleRecords("av_workflowstepassignment", filterPersona,
                        new ColumnSet(new string[] { "av_assignedtouserid" }), service);
                    tracer.Trace("Search for personas ended");
                    tracer.Trace("Individuals matching those roles = {0}", personaList.Count);
                    foreach (var singlePersona in personaList)
                    {
                        tracer.Trace("Processing user: {0}", singlePersona.GetAttributeValue<EntityReference>("av_assignedtouserid").Id);
                        userId = "{\"userId\":\"" + singlePersona.GetAttributeValue<EntityReference>("av_assignedtouserid").Id.ToString() + "\",";
                        //
                        // Exclude members of 'Contracting Group' (US 2356)
                        // Exclusion removed: US 7433
                        //if (VerifyMembershipContractingGroupTeam(singlePersona.GetAttributeValue<EntityReference>("av_assignedtouserid"), service))
                        //{
                        //    coiId = "\"coiId\":\"EXCLUDED\",";
                        //    //continue;
                        //}
                        //else
                        //{
                            // Find COI
                            FilterExpression filterCOI = new FilterExpression();
                            filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("av_submissionid").Id);
                            filterCOI.AddCondition("av_userid", ConditionOperator.Equal, singlePersona.GetAttributeValue<EntityReference>("av_assignedtouserid").Id);
                            var coiList = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(new string[] { "avtex_overallstatus" }), service);
                            if (coiList.Count == 0)
                            {
                                coiId = "\"coiId\":\"\",";
                                // No COI

                            }
                            else
                            {
                                // If not cleared COI then send email with hyperlink
                                bool responded = false;
                                foreach (var singleCOI in coiList)
                                {
                                    if (singleCOI.Contains("avtex_overallstatus") && GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", singleCOI.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service) != "Waiting For Feedback")
                                    {
                                        responded = true;
                                        coiId = "\"coiId\":\"\",";
                                        break;
                                    }
                                }

                                if (!responded)
                                {
                                    tracer.Trace("Sending COI Id");
                                    // Send COI Reminder
                                    //
                                    coiId = "\"coiId\":\"" + coiList[0].Id.ToString() + "\",";
                                }
                            }
                        // 7433 }
                        sb.Append(userId + coiId + dispositionId + ",");
                        userId = "";
                        coiId = "";
                    }

                }

                if (sb.ToString().Length > 1)
                {
                    string payload = sb.ToString().Substring(0, sb.ToString().Length - 1);// remove last comma
                    payload = "[" + payload + "]";
                    tracer.Trace(payload);
                    // call flow
                    const string variableName = "avtex_DispositionActivationNotificationUrl";
                    string variableValue = "";
                    if (!string.IsNullOrEmpty(variableName))
                    {
                        FilterExpression filterDefinition = new FilterExpression();
                        filterDefinition.AddCondition("schemaname", ConditionOperator.Equal, variableName);
                        var definitionRecord = FetchMultipleRecords("environmentvariabledefinition", filterDefinition, new ColumnSet(new string[] { "defaultvalue" }), service).FirstOrDefault();
                        if (definitionRecord != null)
                        {
                            // get current value if available
                            FilterExpression filterValue = new FilterExpression();
                            filterValue.AddCondition("environmentvariabledefinitionid", ConditionOperator.Equal, definitionRecord.Id);
                            var valueRecord = FetchMultipleRecords("environmentvariablevalue", filterValue, new ColumnSet(new string[] { "value" }), service).FirstOrDefault();
                            if (valueRecord != null)
                            {
                                variableValue = valueRecord.GetAttributeValue<string>("value");
                            }
                            if (string.IsNullOrEmpty(variableValue))
                            {
                                variableValue = definitionRecord.GetAttributeValue<string>("defaultvalue");
                            }
                        }
                        if (!string.IsNullOrEmpty(variableValue))
                        {
                            HttpWebRequest flowRequest = (HttpWebRequest)WebRequest.Create(variableValue);
                            flowRequest.Method = "POST";
                            flowRequest.ContentType = "application/json";
                            flowRequest.ContentLength = payload.Length;
                            flowRequest.UserAgent = "Mozilla/5.0 (compatible; MSIE 9.0; Windows NT 6.1; WOW64; Trident/5.0)";
                            flowRequest.AllowAutoRedirect = false;
                            Stream flowStream = flowRequest.GetRequestStream();
                            byte[] flowInput = Encoding.UTF8.GetBytes(payload);
                            flowStream.Write(flowInput, 0, flowInput.Length);
                            flowStream.Close();
                            WebResponse flowResponse = flowRequest.GetResponse();
                            flowResponse.Close();
                            tracer.Trace(flowResponse.ToString());

                        }

                    }

                    // end 5261
                    //Entity entity = service.Retrieve(context.PrimaryEntityName, context.PrimaryEntityId, 
                    //new ColumnSet(new string[] { "av_submissionid", "avtex_dispositionoptionalfilter" }));
                    //Entity parentSubmission = service.Retrieve("av_submission", entity.GetAttributeValue<EntityReference>("av_submissionid").Id, 
                    //    new ColumnSet(new string[] { "avtex_programbranchchiefuserid", "avtex_contractingofficeruserid", "avtex_ssa", "avtex_sseb",
                    //        "avtex_tepuserid", "avtex_contractingbranchchiefuserid", "avtex_costreviewer"}));
                    //    //// ASSUMPTION 1: That we verify un-cleared COI for those appearing in WorkflowStep optional filter
                    //    if (entity.Contains("avtex_dispositionoptionalfilter") && entity.GetAttributeValue<EntityReference>("avtex_dispositionoptionalfilter") != null)
                    //{
                    //    // Find corresponding reviewer
                    //    string fieldName = service.Retrieve("avtex_dispositionoptionalfilter", entity.GetAttributeValue<EntityReference>("avtex_dispositionoptionalfilter").Id, new ColumnSet(new string[] { "avtex_logicalname" })).GetAttributeValue<string>("avtex_logicalname");
                    //    if (parentSubmission.Contains(fieldName) && parentSubmission.GetAttributeValue<EntityReference>(fieldName) != null)
                    //    {
                    //        this.userReference.Set(executionContext, parentSubmission.GetAttributeValue<EntityReference>(fieldName));
                    //        // Exclude members of 'Contracting Group' (US 2356)
                    //        if (VerifyMembershipContractingGroupTeam(parentSubmission.GetAttributeValue<EntityReference>(fieldName), service))
                    //        {
                    //            tracer.Trace("Selected User: {0}", this.userReference.Get(executionContext));
                    //            return;
                    //        }
                    //        // Find COI
                    //        FilterExpression filterCOI = new FilterExpression();
                    //        filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                    //        filterCOI.AddCondition("av_userid", ConditionOperator.Equal, parentSubmission.GetAttributeValue<EntityReference>(fieldName).Id);
                    //        var coiList = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(new string[] { "avtex_overallstatus" }), service);
                    //        if (coiList.Count == 0)
                    //        {
                    //            // No COI
                    //        }
                    //        else
                    //        {
                    //            // If not cleared COI then send email with hyperlink
                    //            bool responded = false;
                    //            foreach(var singleCOI in coiList)
                    //            {
                    //                if (singleCOI.Contains("avtex_overallstatus") && GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", singleCOI.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service) != "Waiting For Feedback")
                    //                {
                    //                    responded = true;
                    //                    break;
                    //                }
                    //            }

                    //            if (!responded)
                    //            {
                    //                tracer.Trace("Building hyperlink");
                    //                // Send COI Reminder
                    //                //
                    //                this.coiReference.Set(executionContext, coiList[0].ToEntityReference());
                    //            }
                    //        }
                    //    }
                    //}
                }
            }
            catch (Exception e)
            {
                string errorMessage = string.Format("{0} - {1} : UserId: {2}", e.Message, e.StackTrace, this.userReference.Get(executionContext).ToString());
                throw new InvalidPluginExecutionException(errorMessage);
            }
        }

        #region helpers
        public List<Entity> FetchMultipleRecords(string entityName, FilterExpression filter, ColumnSet columnset, IOrganizationService crmService)
        {
            List<Entity> fetchedRecords = new List<Entity>();
            if (!string.IsNullOrEmpty(entityName))
            {
                RetrieveMultipleRequest retrieveRequest = new RetrieveMultipleRequest();
                QueryExpression query = new QueryExpression();
                query.EntityName = entityName;
                query.ColumnSet = columnset;
                query.Criteria = filter;
                query.NoLock = true;
                retrieveRequest.Query = query;
                RetrieveMultipleResponse retrieveResponse = (RetrieveMultipleResponse)crmService.Execute(retrieveRequest);
                fetchedRecords = retrieveResponse.EntityCollection.Entities.ToList();
            }
            //
            return fetchedRecords;
        }

        public static string GetOptionSetValueLabel(string entityName, string attributeName, int optionsetvalue, IOrganizationService crmService)
        {
            string fetchedLabel = String.Empty;
            RetrieveAttributeRequest attributeRequest = new RetrieveAttributeRequest()
            {
                EntityLogicalName = entityName,
                LogicalName = attributeName,
                RetrieveAsIfPublished = true
            };
            RetrieveAttributeResponse response = (RetrieveAttributeResponse)crmService.Execute(attributeRequest);
            AttributeMetadata metadata = (AttributeMetadata)response.AttributeMetadata;
            string optionsetType = metadata.GetType().Name.ToLowerInvariant();
            Microsoft.Xrm.Sdk.Label metadataLabel = null;
            switch (optionsetType)
            {
                case "picklistattributemetadata":
                    PicklistAttributeMetadata picklistAttributes = (PicklistAttributeMetadata)metadata;
                    metadataLabel = (from l in picklistAttributes.OptionSet.Options
                                     where l.Value == optionsetvalue
                                     select l.Label).FirstOrDefault();
                    break;
                case "statusattributemetadata":
                    StatusAttributeMetadata statusAttributes = (StatusAttributeMetadata)metadata;
                    metadataLabel = (from l in statusAttributes.OptionSet.Options
                                     where l.Value == optionsetvalue
                                     select l.Label).FirstOrDefault();
                    break;
                case "stateattributemetadata":
                    StateAttributeMetadata stateAttributes = (StateAttributeMetadata)metadata;
                    metadataLabel = (from l in stateAttributes.OptionSet.Options
                                     where l.Value == optionsetvalue
                                     select l.Label).FirstOrDefault();
                    break;
            }
            if (metadataLabel != null)
            {
                fetchedLabel = metadataLabel.UserLocalizedLabel.Label;
            }

            return fetchedLabel;
        }

        public bool VerifyMembershipContractingGroupTeam(EntityReference userReference, IOrganizationService service)
        {
            bool isMember = false;
            FilterExpression filterTeam = new FilterExpression();
            filterTeam.AddCondition("name", ConditionOperator.Equal, "Contracting Group");
            var teamRecord = FetchMultipleRecords("team", filterTeam, new ColumnSet(false), service).FirstOrDefault();
            if (teamRecord != null)
            {
                FilterExpression filterMembership = new FilterExpression();
                filterMembership.AddCondition("teamid", ConditionOperator.Equal, teamRecord.Id);
                filterMembership.AddCondition("systemuserid", ConditionOperator.Equal, userReference.Id);
                var membershipRecord = FetchMultipleRecords("teammembership", filterMembership, new ColumnSet(false), service).FirstOrDefault();
                if (membershipRecord != null)
                {
                    isMember = true;
                }
            }
            else
            {
                throw new InvalidPluginExecutionException("'Contracting Group' team has not been configured. Please consult with your System Administrator.");
            }

            return isMember;
        }

        #endregion
        #region parameters

        [Output("User")]
        [ReferenceTarget("systemuser")]
        public OutArgument<EntityReference> userReference { get; set; }

        [Output("COI Assessment")]
        [ReferenceTarget("av_coiassessment")]
        public OutArgument<EntityReference> coiReference { get; set; }

        #endregion
    }
}