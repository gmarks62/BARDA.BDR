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
    public class RemoveDashFromGUID : CodeActivity
    {
        #region "Parameter Definition"
        [RequiredArgument]
        [Input("Record GUID")]
        [Default("")]
        public InArgument<String> RecordGUID { get; set; }


        [Output("Record ID W/O Dash")]
        public OutArgument<string> RecordID { get; set; }

        #endregion

        protected override void Execute(CodeActivityContext executionContext)
        {   
            String recordGUID = this.RecordGUID.Get(executionContext);

            Guid r = new Guid(recordGUID);
            string result = r.ToString("N").ToUpper();


            this.RecordID.Set(executionContext, result);

        }


    }
}

