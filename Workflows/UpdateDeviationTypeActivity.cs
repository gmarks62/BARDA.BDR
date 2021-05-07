using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;

namespace UpdateDeviationType
{
    public class UpdateDeviationTypeActivity : CodeActivity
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
                tracer.Trace("Started UpdateDeviationTypeActivity");
                Entity preimage = new Entity();
                Entity postimage = new Entity();
                if (context.PreEntityImages.Contains("avtex_shipmentdeviationtype") && context.PreEntityImages["avtex_shipmentdeviationtype"] is Entity)
                {
                    preimage = (Entity)context.PreEntityImages["avtex_shipmentdeviationtype"];
                }
                if (context.PostEntityImages.Contains("avtex_shipmentdeviationtype") && context.PostEntityImages["avtex_shipmentdeviationtype"] is Entity)
                {
                    postimage = (Entity)context.PostEntityImages["avtex_shipmentdeviationtype"];
                }
                if (preimage.Contains("avtex_name") && postimage.Contains("avtex_name") && preimage.GetAttributeValue<string>("avtex_name") != postimage.GetAttributeValue<string>("avtex_name"))
                {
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
                    int? targetToUpdate = null;
                    foreach (var singleOption in retrievedOptionSetMetadata.Options)
                    {
                        tracer.Trace(singleOption.Label.UserLocalizedLabel.Label);
                        if (singleOption.Label.UserLocalizedLabel.Label == preimage.GetAttributeValue<string>("avtex_name"))
                        {
                            targetToUpdate = singleOption.Value;
                            tracer.Trace("Value to update: {0}", singleOption.Value);
                            break;
                        }
                    }
                    if (targetToUpdate != null)
                    {
                        UpdateOptionValueRequest updateOptionValueRequest =
                        new UpdateOptionValueRequest
                        {
                            OptionSetName = _globalOptionSetName,
                            // Update the second option value.
                            Value = targetToUpdate.Value,
                            Label = new Label(postimage.GetAttributeValue<string>("avtex_name"), _languageCode)
                        };
                        service.Execute(updateOptionValueRequest);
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