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
using System.ServiceModel;

namespace Avtex.DRIVe.WorkflowTools
{


    public class AssociateEntity : CodeActivity
    {
        #region "Parameter Definition"
        [RequiredArgument]
        [Input("Relationship Name")]
        [Default("")]
        public InArgument<String> RelationshipName { get; set; }

        [RequiredArgument]
        [Input("Relationship Entity Name")]
        [Default("")]
        public InArgument<String> RelationshipEntityName { get; set; }

        [RequiredArgument]
        [Input("Entity 1 Record URL")]
        [ReferenceTarget("")]
        public InArgument<String> entity1RecordURL { get; set; }

        [RequiredArgument]
        [Input("Entity 2 Record URL")]
        [ReferenceTarget("")]
        public InArgument<String> entity2RecordURL { get; set; }



        #endregion

        protected override void Execute(CodeActivityContext executionContext)
        {

            #region "Load CRM Service from context"

            Common objCommon = new Common(executionContext);
            objCommon.tracingService.Trace("Load CRM Service from context --- OK");
            #endregion

            #region "Read Parameters"
            String _relationshipName = this.RelationshipName.Get(executionContext);
            String _relationshipEntityName = this.RelationshipEntityName.Get(executionContext);
            String _entity1recordURL = this.entity1RecordURL.Get(executionContext);
            String _entity2recordURL = this.entity2RecordURL.Get(executionContext);
            if (_entity1recordURL == null || _entity1recordURL == "")
            {
                return;
            }
            if (_entity2recordURL == null || _entity2recordURL == "")
            {
                return;
            }

            string[] url1Parts = _entity1recordURL.Split("?".ToArray());
            string[] url1Params = url1Parts[1].Split("&".ToCharArray());
            string entity1ObjectTypeCode = url1Params[0].Replace("etc=", "");
            string entity1Name = objCommon.sGetEntityNameFromCode(entity1ObjectTypeCode, objCommon.service);
            string entity1Id = url1Params[1].Replace("id=", "");
            objCommon.tracingService.Trace("Entity 1 ObjectTypeCode=" + entity1ObjectTypeCode + "--Id=" + entity1Id);

            string[] url2Parts = _entity2recordURL.Split("?".ToArray());
            string[] url2Params = url2Parts[1].Split("&".ToCharArray());
            string entity2ObjectTypeCode = url2Params[0].Replace("etc=", "");
            string entity2Name = objCommon.sGetEntityNameFromCode(entity2ObjectTypeCode, objCommon.service);
            string entity2Id = url2Params[1].Replace("id=", "");
            objCommon.tracingService.Trace("Entity 2 ObjectTypeCode=" + entity2ObjectTypeCode + "--Id=" + entity2Id);



            #endregion


            #region "Associate Execution"

            try
            {
                Common commonClass = new Common(executionContext);
                commonClass.AssociateEntity(entity1Name, new Guid(entity1Id), _relationshipName, _relationshipEntityName, entity2Name, entity2Id);


            }
            catch (FaultException<OrganizationServiceFault> ex)
            {
                objCommon.tracingService.Trace("Error : {0} - {1}", ex.Message, ex.StackTrace);
                //throw ex;
                // if (ex.Detail.ErrorCode != 2147220937)//ignore if the error is a duplicate insert
                //{
                // throw ex;
                //}
            }
            catch (System.Exception ex)
            {
                objCommon.tracingService.Trace("Error : {0} - {1}", ex.Message, ex.StackTrace);
                //throw ex;
            }
            #endregion

        }


    }
}
