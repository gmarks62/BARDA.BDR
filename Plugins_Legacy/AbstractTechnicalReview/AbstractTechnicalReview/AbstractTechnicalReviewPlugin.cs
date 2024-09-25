using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AbstractTechnicalReview
{
    public class AbstractTechnicalReviewPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public AbstractTechnicalReviewPlugin(string unsecureConfig, string secureConfig)
        {
            _secureConfig = secureConfig;
            _unsecureConfig = unsecureConfig;
        }
        #endregion
        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracer = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);

            try
            {
                Entity entity = (Entity)context.InputParameters["Target"];
                // 6367
                if (context.Stage == (int)PluginStages.PreOperation && context.MessageName == "Create")
                {
                    if (entity.Contains("avtex_submissionid") && entity["avtex_submissionid"] != null)
                    {
                        Entity submissionRecord = service.Retrieve(entity.GetAttributeValue<EntityReference>("avtex_submissionid").LogicalName,
                            entity.GetAttributeValue<EntityReference>("avtex_submissionid").Id, new ColumnSet(new string[] { "avtex_organizationid", "avtex_submissionid" }));
                        if (submissionRecord.Contains("avtex_organizationid") && submissionRecord["avtex_organizationid"] != null)
                        {
                            entity["avtex_organization"] = new EntityReference()
                            {
                                LogicalName = submissionRecord.GetAttributeValue<EntityReference>("avtex_organizationid").LogicalName,
                                Id = submissionRecord.GetAttributeValue<EntityReference>("avtex_organizationid").Id
                            };
                        }
                        if (submissionRecord.Contains("avtex_submissionid") && submissionRecord["avtex_submissionid"] != null)
                        {
                            entity["avtex_submissionidtext"] = submissionRecord.GetAttributeValue<string>("avtex_submissionid");
                        }
                    }

                }
                // end 6367
                if (context.Stage == (int)PluginStages.PostOperation && context.MessageName == "Create")
                {
                    // 2274
                    Entity associatedSubmission = service.Retrieve(entity.GetAttributeValue<EntityReference>("avtex_submissionid").LogicalName, entity.GetAttributeValue<EntityReference>("avtex_submissionid").Id, new ColumnSet(false));
                    // 5261
                    FilterExpression filterPBCType = new FilterExpression();
                    filterPBCType.AddCondition("statecode", ConditionOperator.Equal, 0);
                    filterPBCType.AddCondition("av_name", ConditionOperator.Equal, "Program Branch Chief/Designee");
                    var programBranchChiefType = FetchMultipleRecords("av_assignmenttype", filterPBCType, new ColumnSet(false), service).FirstOrDefault();
                    if (programBranchChiefType != null)
                    {
                        // Find all PBCs
                        FilterExpression filterPBC = new FilterExpression();
                        filterPBC.AddCondition("av_assignmenttypeid", ConditionOperator.Equal, programBranchChiefType.Id);
                        filterPBC.AddCondition("av_submissionid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("avtex_submissionid").Id);
                        filterPBC.AddCondition("av_assignedtouserid", ConditionOperator.NotNull);
                        List <Entity> listOfPBC = FetchMultipleRecords("av_workflowstepassignment", filterPBC, new ColumnSet(new string[] { "av_assignedtouserid" }), service);
                        foreach (var singlePBC in listOfPBC)
                        {
                            // Loop thru all abstract records to enable read only access
                            FilterExpression filterAllAbstract = new FilterExpression();
                            filterAllAbstract.AddCondition("avtex_submissionid", ConditionOperator.Equal, associatedSubmission.Id);
                            filterAllAbstract.AddCondition("statecode", ConditionOperator.Equal, 0);
                            List<Entity> abstractList = FetchMultipleRecords("avtex_abstracttechnicalreview", filterAllAbstract, new ColumnSet(false), service);
                            foreach (var singleAbstract in abstractList)
                            {
                                tracer.Trace("Connecting abstract {0} at {1}", singleAbstract.Id, DateTime.Now);
                                PrincipalAccess userAccess = new PrincipalAccess();
                                userAccess.Principal = singlePBC.GetAttributeValue<EntityReference>("av_assignedtouserid");
                                userAccess.AccessMask = AccessRights.ReadAccess;
                                GrantAccessRequest accessRequest = new GrantAccessRequest();
                                accessRequest.PrincipalAccess = userAccess;
                                accessRequest.Target = new EntityReference() { LogicalName = "avtex_abstracttechnicalreview", Id = singleAbstract.Id };
                                OrganizationResponse response = service.Execute(accessRequest);
                                foreach (var singleResult in response.Results)
                                {
                                    tracer.Trace("Abstract Result- {0}: {1}", singleResult.Key, singleResult.Value);
                                }
                            }
                        }

                    }
                    // end 5261
                    tracer.Trace("Share new Abstract Review with PBC successful");
                    //  end 2274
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

        public enum PluginStages
        {
            PreValidation = 10,
            PreOperation = 20,
            MainOperation = 30,
            PostOperation = 40
        }
        #endregion 
    }
}