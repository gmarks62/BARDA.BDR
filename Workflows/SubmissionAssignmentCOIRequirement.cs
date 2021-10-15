using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;
using System.Collections.Generic;
using System.Linq;

namespace SubmissionAssignmentCOIRequirement
{
    public class SubmissionAssignmentCOIRequirementActivity : CodeActivity
    {
        protected override void Execute(CodeActivityContext executionContext)
        {
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                // Entity: Submission Assignment
                Entity entity = service.Retrieve(context.PrimaryEntityName, context.PrimaryEntityId,
                    new ColumnSet(new string[] { "av_submissionid", "av_assignedtouserid" }));
                // Verify if user is exempted (member of 'Contracting Group' team)
                if (VerifyMembershipContractingGroupTeam(entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), service))
                {
                    return;
                }
                // Find COI
                FilterExpression filterCOI = new FilterExpression();
                filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("av_submissionid").Id);
                filterCOI.AddCondition("av_userid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("av_assignedtouserid").Id);
                var coiList = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(new string[] { "avtex_overallstatus" }), service);
                if (coiList.Count == 0)
                {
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
                            break;
                        }
                    }
                    this.userReference.Set(executionContext, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"));
                    if (!responded)
                    {
                        tracer.Trace("Building hyperlink for COI Id: {0}", coiList[0].Id);
                        // Send COI Reminder
                        //
                        this.coiReference.Set(executionContext, coiList[0].ToEntityReference());
                    }
                }


            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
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