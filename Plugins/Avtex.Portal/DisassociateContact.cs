using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Crm.Sdk.Messages;
using System.Linq;

namespace Avtex.Portal
{
    public class DisassociateContact : IPlugin
    {
        /// <summary>
        /// A plug-in that creates a follow-up task activity when a new account is created.
        /// </summary>
        /// <remarks>Register this plug-in on the Create message, account entity,
        /// and asynchronous mode.
        /// </remarks>
        public void Execute(IServiceProvider serviceProvider)
        {
            //Extract the tracing service for use in debugging sandboxed plug-ins.
            ITracingService tracingService =
                (ITracingService)serviceProvider.GetService(typeof(ITracingService));

            // Obtain the execution context from the service provider.
            IPluginExecutionContext context = (IPluginExecutionContext)
                serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);

            // The InputParameters collection contains all the data passed in the message request.
            /*   if (context.InputParameters.Contains("Target") &&
               context.InputParameters["Target"] is Entity)
               {
                   // Obtain the target entity from the input parameters.
                   Entity entity = (Entity)context.InputParameters["Target"];

                   // Verify that the target entity represents an account.
                   // If not, this plug-in was not registered correctly.
                   if (entity.LogicalName != "avtex_portalaction")
                       return;*/
            try {

                QueryExpression query = GetQueryExpression(context, service);
                string name = query.Criteria?.Conditions.FirstOrDefault(x => x.AttributeName == "avtex_name")?.Values?.FirstOrDefault()?.ToString();
                string param1 = query.Criteria?.Conditions.FirstOrDefault(x => x.AttributeName == "avtex_parameter1")?.Values?.FirstOrDefault()?.ToString();
                string param2 = query.Criteria?.Conditions.FirstOrDefault(x => x.AttributeName == "avtex_parameter2")?.Values?.FirstOrDefault()?.ToString();

                if (name == "Disassociate" && param1 != null && param2 != null)
                {
                    disconnectContectFromOrganization(param1, param2, service);
                }
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException(ex.Message);
            }
        }

        private void removePrimaryContactFromOrg(string contactId, string orgId, IOrganizationService service)
        {
            try
            {
                Entity org = service.Retrieve("account", new Guid(orgId), new ColumnSet("primarycontactid"));
                if (org.Contains("primarycontactid") && org["primarycontactid"] != null)
                {
                    Guid primaryContact = org.GetAttributeValue<EntityReference>("primarycontactid").Id;
                    if (primaryContact == new Guid(contactId))
                    {
                        Entity orgToUpdate = service.Retrieve("account", new Guid(orgId), new ColumnSet("primarycontactid"));
                        orgToUpdate["primarycontactid"] = null;
                        service.Update(orgToUpdate);
                    }
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }
        private void disconnectContectFromOrganization(string contactId, string orgId, IOrganizationService service)
        {
            try
            {
                removePrimaryContactFromOrg(contactId, orgId, service);
                QueryExpression query = new QueryExpression("avtex_contacttoorganization");
                query.ColumnSet = new ColumnSet("avtex_contacttoorganizationid");
                query.Criteria.AddCondition("avtex_organization", ConditionOperator.Equal, orgId);
                query.Criteria.AddCondition("avtex_contact", ConditionOperator.Equal, contactId);

                query.NoLock = true;

                EntityCollection corecords = service.RetrieveMultiple(query);

                if (corecords.Entities.Count > 0) //found duplicate record
                {
                
                    foreach (Entity e in corecords.Entities)
                    {
                        //deactivateRecord(service, e.Id);
                        service.Delete("avtex_contacttoorganization",e.Id);
                    }
                }
                
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        private void deactivateRecord(IOrganizationService service, Guid id)
        {
            try
            {
                SetStateRequest setStateRequest = new SetStateRequest
                {
                    EntityMoniker = new EntityReference("avtex_contacttoorganization", id),
                    State = new OptionSetValue(1),
                    Status = new OptionSetValue(2),
                };
                service.Execute(setStateRequest);
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }
private static QueryExpression GetQueryExpression(IPluginExecutionContext context, IOrganizationService service)
        {
            QueryExpression query = null;
            if (context.InputParameters["Query"] is QueryExpression)
            {
                query = (QueryExpression)context.InputParameters["Query"];
            }

            if (context.InputParameters["Query"] is FetchExpression)
            {
                FetchExpression fetchExpression = (FetchExpression)context.InputParameters["Query"];
                FetchXmlToQueryExpressionRequest req = new FetchXmlToQueryExpressionRequest() { FetchXml = fetchExpression.Query };
                FetchXmlToQueryExpressionResponse response = (FetchXmlToQueryExpressionResponse)service.Execute(req);

                if (response != null)
                {
                    query = response.Query;
                }
            }

            return query;

        }
    }
}
