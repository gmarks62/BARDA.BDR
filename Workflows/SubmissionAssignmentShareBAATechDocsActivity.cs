using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;
using System.Collections.Generic;
using System.Linq;

namespace SubmissionAssigmentShareBAATechDocs
{
    public class SubmissionAssignmentShareBAATechDocsActivity : CodeActivity
    {
        protected override void Execute(CodeActivityContext executionContext)
        {
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                tracer.Trace("Started sharing at {0}", DateTime.Now);
                Entity entity = (Entity)context.InputParameters["Target"];
                //foreach(var singleAttribute in entity.Attributes)
                //{
                //    tracer.Trace("{0}:{1}", singleAttribute.Key, singleAttribute.Value);
                //}
                if (entity.Contains("av_submissionid") && entity.Contains("av_assignedtouserid"))
                {
                    if (VerifyUserCOI(entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), entity.GetAttributeValue<EntityReference>("av_submissionid"),service, tracer))
                    {
                        tracer.Trace("Starting sharing process");
                        ShareBAATechnicalReviews(entity.GetAttributeValue<EntityReference>("av_submissionid").Id, entity.GetAttributeValue<EntityReference>("av_assignedtouserid"), service, tracer);
                    }
                }
                else
                {
                    tracer.Trace("No input data in target");
                }
                
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        public bool VerifyUserCOI(EntityReference userReference, EntityReference submissionReference, IOrganizationService service, ITracingService tracer)
        {
            bool coiVerified = false;
            // Check if user does have a COI or needs to create one
            //
            FilterExpression filterCOI = new FilterExpression();
            filterCOI.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, submissionReference.Id);
            filterCOI.AddCondition("av_userid", ConditionOperator.Equal, userReference.Id);
            var associatedCOI = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(new string[] { "avtex_overallstatus" }), service).FirstOrDefault();
            if (associatedCOI == null)
            {
                tracer.Trace("No COI record for {0}", userReference.Id);
            }
            else
            {
                tracer.Trace("COI found");
                if (associatedCOI.Contains("avtex_overallstatus"))
                {
                    var coiStatus = GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", associatedCOI.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service);
                    if (coiStatus != "No Conflict" && coiStatus != "Override Conflict")
                    {
                        tracer.Trace("No COI verified for {0}", userReference.Id);
                    }
                    else
                    {
                        coiVerified = true;
                        tracer.Trace("COI verified found for {0}", userReference.Id);
                    }
                }
                else
                {
                    tracer.Trace("No COI record with a response for {0}", userReference.Id);
                }
            }

            return coiVerified;
        }

        private void ShareBAATechnicalReviews(Guid submissionId, EntityReference userReference, IOrganizationService service, ITracingService tracer)
        {
            // Fetch all associated BAATechnicalReviews
            FilterExpression filterBAA = new FilterExpression();
            filterBAA.AddCondition("avtex_submissionid", ConditionOperator.Equal, submissionId);
            var associatedBAAs = FetchMultipleRecords("avtex_baatechnicalreview", filterBAA, new ColumnSet(false), service);
            foreach (var singleBAA in associatedBAAs)
            {
                tracer.Trace("About to share with {0}", userReference.Id);
                PrincipalAccess userAccess = new PrincipalAccess();
                userAccess.Principal = userReference;
                userAccess.AccessMask = AccessRights.ReadAccess;
                GrantAccessRequest accessRequest = new GrantAccessRequest();
                accessRequest.PrincipalAccess = userAccess;
                accessRequest.Target = new EntityReference() { LogicalName = "avtex_baatechnicalreview", Id = singleBAA.Id };
                service.Execute(accessRequest);
                tracer.Trace("Share successful");
            }
        }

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


    }
}