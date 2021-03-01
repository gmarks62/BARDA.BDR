using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;

namespace Avtex.DRIVe.WorkflowTools
{
    public class BuildTextWithBullets : CodeActivity
    {
        protected override void Execute(CodeActivityContext executionContext)
        {

            IWorkflowContext workflowContext = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService crmservice = serviceFactory.CreateOrganizationService(workflowContext.UserId);
            ITracingService tracingService = executionContext.GetExtension<ITracingService>();

            try
            {

                string name = this.inputStr.Get<string>(executionContext);
                string outputText = "";
                tracingService.Trace("Name is " + name);
                if (!String.IsNullOrEmpty(name))
                {
                    string[] nameArr = name.Split(',');
                    foreach (string inp in nameArr)
                    {
                        outputText += "\u2022 " + inp + System.Environment.NewLine;
                    }
                }

                outputStr.Set(executionContext, outputText);
            }
            catch (System.Exception ex)
            {
                throw new InvalidPluginExecutionException(ex.ToString());
            }
        }

        #region Input/Output Parameters
        [Input("Text to split")]
        [RequiredArgument]
        public InArgument<string> inputStr { get; set; }

        [Output("Output string")]
        public OutArgument<string> outputStr { get; set; }
        #endregion

    }
}


