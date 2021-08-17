using Microsoft.Xrm.Sdk;
using System;
using System.Collections;
using System.Activities;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using Microsoft.Crm.Sdk.Messages;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using Microsoft.Xrm.Sdk.Metadata;
using System.Globalization;

namespace Annotation
{
    public class DeleteOldPDFPortalSubmission : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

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
                if (entity.LogicalName != "annotaton")
                {
                    return;
                }

                if (entity.GetAttributeValue<string>("subject") == "Abstract Submission" && entity.GetAttributeValue<string>("objecttypecode") == "avtex_portalsubmission")
                {
                    deleteAnnotation(entity.GetAttributeValue<EntityReference>("objectid").Id, entity.GetAttributeValue<EntityReference>("objectid").Id, service);
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        public void deleteAnnotation(Guid IdToKeep, Guid portalSubmissionId, IOrganizationService service)
        {
            QueryExpression query = new QueryExpression("annotation");
            query.NoLock = true;
            query.ColumnSet = new ColumnSet("annotationid");
            query.Criteria.AddCondition("annotationid", ConditionOperator.NotEqual, IdToKeep);
            query.Criteria.AddCondition("objectid", ConditionOperator.Equal, portalSubmissionId);
            query.Criteria.AddCondition("subject", ConditionOperator.Equal, "Abstract Submission");
            query.Criteria.AddCondition("isdocument", ConditionOperator.Equal, true);
            
            EntityCollection notes = service.RetrieveMultiple(query);
          
            if (notes != null)
            {
                if (notes.Entities.Count > 0)
                {

                    foreach (Entity fundingSource in notes.Entities)
                    {
                        service.Delete("avtex_existingfederalfunding", fundingSource.Id);
                    }
                }
            }
        }
    }
    }
}

