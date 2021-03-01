using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Activities;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Workflow;
using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata.Query;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Avtex.DRIVe.WorkflowTools;

namespace Avtex.DRIVe.WorkflowTools
{
    public class GetProductPrimaryOrganization : CodeActivity
    {
        #region "Input/Output"
        [RequiredArgument]
        [Input("Product")]
        [ReferenceTarget("avtex_product")]
        public InArgument<EntityReference> Product { get; set; }

        [Output("Organization Name")]
        public OutArgument<string> Organization { get; set; }
        #endregion


        protected override void Execute(CodeActivityContext executionContext)
        {

            #region "Load CRM Service from context"

            Common objCommon = new Common(executionContext);
            objCommon.tracingService.Trace("Load CRM Service from context --- OK");
            #endregion

            #region "Read Parameters"
            EntityReference _Product = this.Product.Get(executionContext);

            if (_Product == null)
            {
                return;
            }
            
        
            Guid ProductID = _Product.Id;
            objCommon.tracingService.Trace("ProductID=" + ProductID);
            #endregion


            #region "Retrieve Field"
            Entity Product = objCommon.service.Retrieve(_Product.LogicalName, ProductID, new ColumnSet("avtex_organization"));
            if (Product != null)
            {
                if (Product.Contains("avtex_organization"))
                {
                    Entity Account = objCommon.service.Retrieve("account", Product.GetAttributeValue<EntityReference>("avtex_organization").Id, new ColumnSet("name"));
                    this.Organization.Set(executionContext, Account.GetAttributeValue<string>("name"));
                }
            }
            #endregion

        }
    }
}
