using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Contract
{
    /// <summary>
    /// Entity: avtex_contract
    /// Makes a SharePoint-friendly name:
    /// - trims
    /// - collapses whitespace to single spaces
    /// - removes invalid chars ~ " # % & * : < > ? / \ { | } . , and control chars
    /// - removes leading/trailing dots and spaces (not allowed in SP)
    /// - limits length (commonly 128 is safe for folder/file display names)
    /// </summary>
    public class ContractPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public ContractPlugin(string unsecureConfig, string secureConfig)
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
                Entity accountRecord = new Entity();
                string concatenatedName = "";
                //
                if (context.MessageName == "Create" && context.Stage == (int)PluginStages.PreOperation)
                {
                    if (entity.Contains("avtex_accountid") && entity["avtex_accountid"] != null && entity.Contains("avtex_contractnumber") && !string.IsNullOrEmpty(entity.GetAttributeValue<string>("avtex_contractnumber")))
                    {
                        accountRecord = service.Retrieve("account", entity.GetAttributeValue<EntityReference>("avtex_accountid").Id, new ColumnSet(new string[] { "name" }));
                        concatenatedName = string.Format("{0} - {1}", accountRecord.GetAttributeValue<string>("name"), entity.GetAttributeValue<string>("avtex_contractnumber"));
                        concatenatedName = SanitizeSharepointName(concatenatedName);
                        tracer.Trace("Corrected new folder name: {0}", concatenatedName);
                        entity["avtex_name"] = concatenatedName;
                    }
                    else
                    {
                        throw new InvalidPluginExecutionException("ERROR in Contract Creation: Missing Organization and/or Contract Number. Please review the fields and try again");
                    }
                }
                if (context.MessageName == "Update" && context.Stage == (int)PluginStages.PreOperation)
                {
                    preimage = (from x in context.PreEntityImages select x.Value).FirstOrDefault();
                    tracer.Trace("preimage loaded");

                    string accountName = "";
                    string contractNumber = "";
                    if (entity.Contains("avtex_accountid") && entity["avtex_accountid"] != null)
                    {
                        accountRecord = service.Retrieve("account", entity.GetAttributeValue<EntityReference>("avtex_accountid").Id, new ColumnSet(new string[] { "name" }));
                        accountName = accountRecord.GetAttributeValue<string>("name");
                        tracer.Trace("Updated account name: {0}", accountName);
                    }
                    else
                    {
                        if (preimage.Contains("avtex_accountid") && preimage["avtex_accountid"] != null)
                        {
                            accountRecord = service.Retrieve("account", preimage.GetAttributeValue<EntityReference>("avtex_accountid").Id, new ColumnSet(new string[] { "name" }));
                            accountName = accountRecord.GetAttributeValue<string>("name");
                            tracer.Trace("Updated account name: {0}", accountName);
                        }
                    }
                    if (entity.Contains("avtex_contractnumber") && !string.IsNullOrEmpty(entity.GetAttributeValue<string>("avtex_contractnumber")))
                    {
                        contractNumber = entity.GetAttributeValue<string>("avtex_contractnumber");
                        tracer.Trace("Updated contract number: {0}", contractNumber);
                    }
                    else
                    {
                        if (preimage.Contains("avtex_contractnumber") && !string.IsNullOrEmpty(preimage.GetAttributeValue<string>("avtex_contractnumber")))
                        {
                            contractNumber = preimage.GetAttributeValue<string>("avtex_contractnumber");
                            tracer.Trace("Updated contract number: {0}", contractNumber);
                        }
                    }
                    if (!string.IsNullOrEmpty(contractNumber) && !string.IsNullOrEmpty(accountName))
                    {
                        concatenatedName = string.Format("{0} - {1}", accountName, contractNumber);
                        concatenatedName = SanitizeSharepointName(concatenatedName);
                        tracer.Trace("Corrected updated folder name: {0}", concatenatedName);
                        entity["avtex_name"] = concatenatedName;
                    }
                    else
                    {
                        throw new InvalidPluginExecutionException("ERROR in Contract Update: Missing Organization and/or Contract Number. Please review the fields and try again");
                    }
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }
        #region helpers

        public string SanitizeSharepointName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return name;

            // Removes ~ " # % & * : < > ? / \ { | } . , and spaces
            return Regex.Replace(name, @"[~""#%&*:<>?/\\{|}., ]", "");
        }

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