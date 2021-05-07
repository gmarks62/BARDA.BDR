using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;

namespace DeleteDeviationType
{
    public class DeleteDeviationTypeActivity : CodeActivity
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
                tracer.Trace("Started DeleteDeviationTypeActivity");
                Entity entity = new Entity();
                if (context.PreEntityImages.Contains("avtex_shipmentdeviationtype") && context.PreEntityImages["avtex_shipmentdeviationtype"] is Entity)
                {
                    entity = (Entity)context.PreEntityImages["avtex_shipmentdeviationtype"];
                }

                if (entity.Contains("avtex_name"))
                {
                    tracer.Trace("Name found : {0}", entity.GetAttributeValue<string>("avtex_name"));

                    // get all options first
                    RetrieveOptionSetRequest retrieveOptionSetRequest =
                    new RetrieveOptionSetRequest
                    {
                        Name = _globalOptionSetName
                    };
                    RetrieveOptionSetResponse retrieveOptionSetResponse = (RetrieveOptionSetResponse)service.Execute(retrieveOptionSetRequest);
                    tracer.Trace("options retrieved");
                    // Access the retrieved OptionSetMetadata.
                    OptionSetMetadata retrievedOptionSetMetadata = (OptionSetMetadata)retrieveOptionSetResponse.OptionSetMetadata;
                    // Fetch value of target to delete
                    int? targetToDelete = null;
                    foreach (var singleOption in retrievedOptionSetMetadata.Options)
                    {
                        tracer.Trace(singleOption.Label.UserLocalizedLabel.Label);
                        if (singleOption.Label.UserLocalizedLabel.Label == entity.GetAttributeValue<string>("avtex_name"))
                        {
                            targetToDelete = singleOption.Value;
                            tracer.Trace("Value to delete: {0}", singleOption.Value);
                            break;
                        }
                    }
                    if (targetToDelete != null)
                    {
                        DeleteOptionValueRequest deleteOptionValueRequest =
                        new DeleteOptionValueRequest
                        {
                            OptionSetName = _globalOptionSetName,
                            Value = targetToDelete.Value
                        };
                        tracer.Trace("About to delete");
                        // Execute the request.
                        service.Execute(deleteOptionValueRequest);
                        //Publish the OptionSet
                        PublishXmlRequest publishRequest = new PublishXmlRequest { ParameterXml = String.Format("<importexportxml><optionsets><optionset>{0}</optionset></optionsets></importexportxml>", _globalOptionSetName) };
                        tracer.Trace("About to publish");
                        service.Execute(publishRequest);
                    }
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }
    }
}