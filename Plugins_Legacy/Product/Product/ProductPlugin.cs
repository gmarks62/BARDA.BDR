using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Linq;

namespace Product
{
    public class ProductPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public ProductPlugin(string unsecureConfig, string secureConfig)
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
                Entity preimage = new Entity();
                int treatmentcoursesAuthorizedForShipment = 0;
                int treatmentcoursesOrdered = 0;
                if (context.Stage == (int)PluginStages.PreOperation && (context.MessageName == "Create" || context.MessageName == "Update"))
                {
                    if (context.MessageName== "Update")
                    {
                        preimage = (from x in context.PreEntityImages
                                    select x.Value).FirstOrDefault();
                    }
                    if (entity.Contains("avtex_treatmentcoursesauthorizedforshipment") || entity.Contains("avtex_treatmentcoursesordered"))
                    {
                        if (entity.Contains("avtex_treatmentcoursesauthorizedforshipment"))
                        {
                            treatmentcoursesAuthorizedForShipment = entity.GetAttributeValue<int>("avtex_treatmentcoursesauthorizedforshipment");
                        } else if (preimage.Contains("avtex_treatmentcoursesauthorizedforshipment"))
                        {
                            treatmentcoursesAuthorizedForShipment = preimage.GetAttributeValue<int>("avtex_treatmentcoursesauthorizedforshipment");
                        }
                        if (entity.Contains("avtex_treatmentcoursesordered"))
                        {
                            treatmentcoursesOrdered = entity.GetAttributeValue<int>("avtex_treatmentcoursesordered");
                        }
                        else if (preimage.Contains("avtex_treatmentcoursesordered"))
                        {
                            treatmentcoursesOrdered = preimage.GetAttributeValue<int>("avtex_treatmentcoursesordered");
                        }
                        entity["avtex_treatmentcoursesavailable"] = treatmentcoursesAuthorizedForShipment - treatmentcoursesOrdered;
                    }
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        public enum PluginStages
        {
            PreValidation = 10,
            PreOperation = 20,
            MainOperation = 30,
            PostOperation = 40
        }
    }
}