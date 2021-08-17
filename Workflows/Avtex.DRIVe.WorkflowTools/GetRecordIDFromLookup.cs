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
    public class GetRecordIDFromLookup : CodeActivity
    {
        #region "Parameter Definition"
        [RequiredArgument]
        [Input("Record URL")]
        [Default("")]
        public InArgument<String> RecordURL { get; set; }

        [RequiredArgument]
        [Input("Entity Logical Name")]
        [Default("avtex_portalsubmission")]
        public InArgument<String> EntityName { get; set; }

        [RequiredArgument]
        [Input("Lookup Field Name")]
        [Default("avtex_submissionid")]
        public InArgument<String> FieldName { get; set; }


        [Output("Record ID")]
        public OutArgument<string> RecordID { get; set; }

        #endregion

        protected override void Execute(CodeActivityContext executionContext)
        {

            #region "Load CRM Service from context"
            Common objCommon = new Common(executionContext);
            objCommon.tracingService.Trace("Load CRM Service from context --- OK");
            #endregion

            #region "Read Parameters"
            string recordURL = this.RecordURL.Get(executionContext);
            string entityName = this.EntityName.Get(executionContext);
            string fieldName = this.FieldName.Get(executionContext);

            objCommon.tracingService.Trace("record URL: " + recordURL);
            objCommon.tracingService.Trace("entityName: " + entityName);
            objCommon.tracingService.Trace("fieldName: " + fieldName);
            #endregion

            DRIVeWorkflowTools_Class commonClass = new DRIVeWorkflowTools_Class(objCommon.service, objCommon.tracingService);
            string recordID = commonClass.GetRecordID(recordURL);
            objCommon.tracingService.Trace("recordID: " + recordID);
            string id = "";
            Entity ent = objCommon.service.Retrieve(entityName, new Guid(recordID), new ColumnSet(fieldName));
            if (ent != null)
            {
                  id  = ent.Contains(fieldName) && ent[fieldName] != null ? ent.GetAttributeValue<EntityReference>(fieldName).Id.ToString() : "";
            }
            objCommon.tracingService.Trace("id: " + id);
            this.RecordID.Set(executionContext, id);
            
        }


    }
}

