using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;

namespace Annotation
{
    public class AnnotationPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public AnnotationPlugin(string unsecureConfig, string secureConfig)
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
                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Create"))
                {
                    if (entity.Contains("objectid") && entity["objectid"] != null && entity.GetAttributeValue<EntityReference>("objectid").LogicalName == "avtex_importlog")
                    {
                        if (entity.Contains("filename") && entity["filename"] != null && entity.Contains("documentbody") && entity["documentbody"] != null)
                        {
                            tracer.Trace("Note with attachment found for Import log");
                            byte[] decodedContentBytes = Convert.FromBase64String(entity.GetAttributeValue<string>("documentbody"));
                            string decodedContent = System.Text.Encoding.UTF8.GetString(decodedContentBytes);
                            Entity updatedImportLog = new Entity("avtex_importlog");
                            updatedImportLog["avtex_body"] = decodedContent;
                            updatedImportLog.Id = entity.GetAttributeValue<EntityReference>("objectid").Id;
                            service.Update(updatedImportLog);
                            tracer.Trace("ImportLog updated");
                        }

                    }
                }

            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        #region helpers

 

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