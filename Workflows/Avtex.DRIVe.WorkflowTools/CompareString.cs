using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Avtex.DRIVe.WorkflowTools
{
    public class CompareStrings : CodeActivity
    {
        #region "Parameter Definition"
        [Input("String1")]
        [Default("")]
        public InArgument<String> string1 { get; set; }

        [Input("String2")]
        [Default("")]
        public InArgument<String> string2 { get; set; }

        [Output("IsEqual")]
        public OutArgument<bool> IsEqual { get; set; }

        #endregion

        protected override void Execute(CodeActivityContext executionContext)
        {

        
            Common objCommon = new Common(executionContext);
            objCommon.tracingService.Trace("Load CRM Service from context --- OK");
          
            var string1 = this.string1.Get(executionContext);
            var string2 = this.string2.Get(executionContext);
            bool result = false;
            if (string1 == null && string2 == null)
            {
                result = true;
            }
            else if ((string1 == null && string2 != null) || (string1 != null && string2 == null))
            {
                result = false;
            }
            else
            {
                result = string1.Equals(string2, StringComparison.OrdinalIgnoreCase);
            }
            this.IsEqual.Set(executionContext, result);
        }

    }
    
}


