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
    public class GetTextFieldRelatedRecord : CodeActivity
    {
        #region "Parameter Definition"
        [RequiredArgument]
        [Input("FieldName (Text field only)")]
        [Default("")]
        public InArgument<String> FieldName { get; set; }

        [RequiredArgument]
        [Input("Record URL")]
        [ReferenceTarget("")]
        public InArgument<String> RecordURL { get; set; }

        [Output("Field Value")]
        public OutArgument<string> FieldValue { get; set; }
        #endregion

        protected override void Execute(CodeActivityContext executionContext)
        {

            #region "Load CRM Service from context"

            Common objCommon = new Common(executionContext);
            objCommon.tracingService.Trace("Load CRM Service from context --- OK");
            #endregion

            #region "Read Parameters"
            String _FieldName = this.FieldName.Get(executionContext);
            objCommon.tracingService.Trace("_FieldName=" + _FieldName);
            String _RecordURL = this.RecordURL.Get(executionContext);

            if (_RecordURL == null || _RecordURL == "")
            {
                return;
            }
            objCommon.tracingService.Trace("_RecordURL=" + _RecordURL);
            string[] urlParts = _RecordURL.Split("?".ToArray());
            string[] urlParams = urlParts[1].Split("&".ToCharArray());

            string ObjectTypeCode = urlParams[0].Replace("etc=", "");
            string ID = urlParams[1].Replace("id=", "");
            objCommon.tracingService.Trace("ObjectTypeCode=" + ObjectTypeCode + "--Id=" + ID);
            #endregion


            #region "Retrieve Field"
            string EntityName = objCommon.sGetEntityNameFromCode(ObjectTypeCode, objCommon.service);
            Entity ent = objCommon.service.Retrieve(EntityName, new Guid(ID), new ColumnSet(_FieldName));
            if (ent != null)
            {
                if (ent.Contains(_FieldName))
                {
                    this.FieldValue.Set(executionContext, ent.GetAttributeValue<string>(_FieldName));
                }
            }
            #endregion

        }
    }
}
