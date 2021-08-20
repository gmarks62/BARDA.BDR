using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;

namespace AntiXSS
{
    public class AntiXSSPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public AntiXSSPlugin(string unsecureConfig, string secureConfig)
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

                if (context.Stage == (int)PluginStages.PreOperation && (context.MessageName == "Create"  || context.MessageName == "Update"))
                {
                    List<string> forbiddenList = new List<string>();
                    forbiddenList.Add("{");
                    forbiddenList.Add("}");
                    forbiddenList.Add("javascript:");
                    forbiddenList.Add("<script");
                    forbiddenList.Add("script>");
                    forbiddenList.Add("script:");
                    forbiddenList.Add("script&colon");
                    forbiddenList.Add("set.constructor");
                    forbiddenList.Add("<");
                    forbiddenList.Add(">");
                    tracer.Trace("list loaded");
                    Dictionary<string, object> attributeList = new Dictionary<string, object>();
                    foreach (var attribute in entity.Attributes)
                    {
                        attributeList.Add(attribute.Key, attribute.Value);
                    }
                    tracer.Trace("dictionary loaded");
                    foreach (var singleAttribute in attributeList)
                    {
                        if (singleAttribute.Value != null && singleAttribute.Value.GetType().Name == "String")
                        {
                            string vulnerable = singleAttribute.Value.ToString();
                            tracer.Trace("Processing {0}", singleAttribute.Key);
                            foreach(var forbidden in forbiddenList)
                            {
                                tracer.Trace("Checking {0}", forbidden);
                                if (singleAttribute.Value.ToString().ToLowerInvariant().IndexOf(forbidden) != -1)
                                {
                                    int indexOffender = singleAttribute.Value.ToString().ToLowerInvariant().IndexOf(forbidden);
                                    tracer.Trace("Offender {0} found", forbidden);
                                    if (indexOffender > 0)
                                    {
                                        vulnerable = string.Format("{0},{1}", singleAttribute.Value.ToString().Substring(0, indexOffender),
                                            singleAttribute.Value.ToString().Substring(indexOffender + forbidden.Length));
                                    }
                                    else
                                    {
                                        vulnerable = singleAttribute.Value.ToString().Substring(forbidden.Length);
                                    }

                                }
                            }
                            if (vulnerable != singleAttribute.Value.ToString())
                            {
                                entity[singleAttribute.Key] = vulnerable;
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        #region Helpers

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