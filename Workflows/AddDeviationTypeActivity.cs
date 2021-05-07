using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;

namespace AddDeviationType
{
    public class AddDeviationTypeActivity : CodeActivity
    {
        private const string _globalOptionSetName = "avtex_deviationtypesoptionset";
        private const int _languageCode = 1033; //English
        protected override void Execute(CodeActivityContext executionContext)
        {
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                tracer.Trace("Started AddDeviationTypeActivity");
                Entity entity = service.Retrieve(context.PrimaryEntityName, context.PrimaryEntityId, new Microsoft.Xrm.Sdk.Query.ColumnSet(new string[] { "avtex_name" }));
                tracer.Trace("Id found: {0}", context.PrimaryEntityId);
                if (entity.Contains("avtex_name"))
                {
                    InsertOptionValueRequest insertOptionValueRequest = new InsertOptionValueRequest
                    {
                        OptionSetName = _globalOptionSetName,
                        Label = new Label(entity.GetAttributeValue<string>("avtex_name"), _languageCode)
                    };
                    tracer.Trace("Ready to save");
                    service.Execute(insertOptionValueRequest);
                    tracer.Trace("Ready to publish");
                    //Publish the OptionSet
                    PublishXmlRequest publishRequest = new PublishXmlRequest { ParameterXml = String.Format("<importexportxml><optionsets><optionset>{0}</optionset></optionsets></importexportxml>", _globalOptionSetName) };
                    service.Execute(publishRequest);
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }
    }
}