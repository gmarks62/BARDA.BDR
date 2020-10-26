using System.Text;
using System.ServiceModel;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Messages;
using System;

namespace COIAssessment
{
    public class CreateKeyPersonnelCOI : IPlugin
    {
        const string coiEntityName = "av_coiassessment";
        const string keypersonnelEntityName = "avtex_keypersonnel";
        const string keypersonnelCOIEntityName = "avtex_keypersonnelcoi";
        public void Execute(IServiceProvider serviceProvider)
        {
            // Obtain the execution context from the service provider.
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));

            if (!context.InputParameters.Contains("Target"))
                throw new InvalidPluginExecutionException("Request does not contain Target entity.");
            Entity e = context.InputParameters["Target"] as Entity;
            if (e == null)
                throw new InvalidPluginExecutionException("Request does not contain Target entity.");

            if (e.LogicalName != coiEntityName)
            {
                return;
            }
            //Create organization service
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);
            ITracingService tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            tracingService.Trace("START CreateKeyPersonnelCOI");
            try
            {
                //Get SubmissionID 
                Entity coi = service.Retrieve(coiEntityName, e.Id, new ColumnSet("av_submissionid"));
                if (coi.Contains("av_submissionid") && coi["av_submissionid"] != null)
                {
                    Guid submissionId = coi.GetAttributeValue<EntityReference>("av_submissionid").Id;
                    tracingService.Trace("SUBMISSION GUID is " + submissionId.ToString());
                    QueryExpression query = new QueryExpression(keypersonnelEntityName);
                    query.NoLock = true;
                    query.ColumnSet = new ColumnSet("avtex_keypersonnelid", "avtex_name");
                    query.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);
                    query.Criteria.AddCondition("avtex_submission", ConditionOperator.Equal, submissionId);
                    EntityCollection kpRecords = service.RetrieveMultiple(query);
                    tracingService.Trace("COUNT Key Personnel Records " + kpRecords.Entities.Count.ToString());
                    foreach (Entity record in kpRecords.Entities)
                    {
                        tracingService.Trace("CREATE KP COI " + record.ToString());
                        createKPCOI(record.Id, e.Id, service);
                    }
                }
                else
                {
                    tracingService.Trace("SUBMISSIONID IS NULL");
                }
            }

            catch (Exception ex)
            {
                tracingService.Trace("AssignPQR: {0}", ex.ToString());
                throw;
            }
        }

        private void createKPCOI(Guid KP, Guid COI, IOrganizationService service)
        {
            Entity kpCOI = new Entity(keypersonnelCOIEntityName);
            kpCOI["avtex_coiassessment"] = new EntityReference(coiEntityName, COI);
            kpCOI["avtex_keypersonnel"] = new EntityReference(keypersonnelEntityName, KP);
            service.Create(kpCOI);
        }
    }
}
