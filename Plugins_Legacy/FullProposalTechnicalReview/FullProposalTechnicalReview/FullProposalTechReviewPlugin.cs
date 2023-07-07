using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FullProposalTechnicalReview
{
    public class FullProposalTechReviewPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public FullProposalTechReviewPlugin(string unsecureConfig, string secureConfig)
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
                            entity.GetAttributeValue<EntityReference>("avtex_submissionid").Id, new ColumnSet(new string[] {"avtex_organizationid","avtex_submissionid"}));
                        if (submissionRecord.Contains("avtex_organizationid") && submissionRecord["avtex_organizationid"] != null)
                        { 
                            entity["avtex_organization"] = new EntityReference(){LogicalName = submissionRecord.GetAttributeValue<EntityReference>("avtex_organizationid").LogicalName,
                            Id = submissionRecord.GetAttributeValue<EntityReference>("avtex_organizationid").Id};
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
                    //2290
                    List<string> personas = new List<string>();
                    personas.Add("Program Branch Chief/Designee");
                    personas.Add("Program Officer");
                    personas.Add("SME");
                    FilterExpression filterPersonas = new FilterExpression();
                    filterPersonas.AddCondition("av_name", ConditionOperator.In, personas.ToArray());
                    List<Entity> roleList = FetchMultipleRecords("av_assignmenttype", filterPersonas, new ColumnSet(false), service);
                    tracer.Trace("Roles found");
                    //remove List<Guid> roleIds = new List<Guid>();
                    foreach (var singleRole in roleList)
                    {
                        FilterExpression filterAssignment = new FilterExpression();
                        filterAssignment.AddCondition("av_assignmenttypeid", ConditionOperator.Equal, singleRole.Id);
                        filterAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("avtex_submissionid").Id);
                        List<Entity> assignmentList = FetchMultipleRecords("av_workflowstepassignment", filterAssignment, new ColumnSet(new string[] { "av_assignedtouserid" }), service);
                        tracer.Trace("Submission assignments found {0}", assignmentList.Count);
                        foreach (var singleAssignment in assignmentList)
                        {
                            FilterExpression filterAllAbstract = new FilterExpression();
                            filterAllAbstract.AddCondition("avtex_submissionid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("avtex_submissionid").Id);
                            filterAllAbstract.AddCondition("statecode", ConditionOperator.Equal, 0);
                            List<Entity> proposalList = FetchMultipleRecords(context.PrimaryEntityName, filterAllAbstract, new ColumnSet(false), service);
                            foreach (var singleProposal in proposalList)
                            {
                                tracer.Trace("Connecting proposal {0} at {1}", singleProposal.Id, DateTime.Now);
                                PrincipalAccess userAccess = new PrincipalAccess();
                                userAccess.Principal = singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid");
                                userAccess.AccessMask = AccessRights.ReadAccess;
                                GrantAccessRequest accessRequest = new GrantAccessRequest();
                                accessRequest.PrincipalAccess = userAccess;
                                accessRequest.Target = new EntityReference() { LogicalName = context.PrimaryEntityName, Id = singleProposal.Id };
                                OrganizationResponse response = service.Execute(accessRequest);
                                foreach (var singleResult in response.Results)
                                {
                                    tracer.Trace("Full Result- {0}: {1}", singleResult.Key, singleResult.Value);
                                }
                            }
                        }
                    }
                    // end 2290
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