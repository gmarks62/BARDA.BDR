using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;

namespace DocumentLog
{
    public class DocumentLogPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public DocumentLogPlugin(string unsecureConfig, string secureConfig)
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

                if (context.Stage == (int)PluginStages.PreOperation && context.MessageName == "Create")
                {
                    if (entity.Contains("avtex_entityname") && entity.GetAttributeValue<string>("avtex_entityname") == "avtex_contract" && entity.Contains("avtex_entityid") && !string.IsNullOrEmpty(entity.GetAttributeValue<string>("avtex_entityid")))
                    {
                        tracer.Trace("Contract Info Found");
                        Entity contractRecord = service.Retrieve("avtex_contract", new Guid(entity.GetAttributeValue<string>("avtex_entityid")), new ColumnSet(new string[] { "avtex_contractnumber" }));
                        tracer.Trace("Contract Found");
                        entity["avtex_name"] = contractRecord.GetAttributeValue<string>("avtex_contractnumber");
                    }
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }
        #region  helpers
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