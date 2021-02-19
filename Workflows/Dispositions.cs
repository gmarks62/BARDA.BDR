using System;
using System.Activities;
using System.ServiceModel;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Workflow;
using Microsoft.Xrm.Sdk.Query;

namespace Dispositions
{
    public class GetReviewer : CodeActivity
    {
        [Output("Reviewer Reference")]
        [ReferenceTarget("av_workflowstep")]
        public OutArgument<EntityReference> Reviewer { get; set; }

        protected override void Execute(CodeActivityContext context)
        {
            #region SET contexts
            //Create the context
            var workflowContext = context.GetExtension<IWorkflowContext>();
            var serviceFactory = context.GetExtension<IOrganizationServiceFactory>();

            var service = serviceFactory.CreateOrganizationService(workflowContext.InitiatingUserId) ?? serviceFactory.CreateOrganizationService(null);

            //Extract the tracing service for use in debugging
            var trace = context.GetExtension<ITracingService>();

            //trace.Trace("AssemblyVersion 1.0.*");
            #endregion

            try
            {
                //av_workflowStep
                var entityId = workflowContext.PrimaryEntityId;
                var entityName = workflowContext.PrimaryEntityName;
                trace.Trace(entityName);
                //create the column set for the primary entity
                //Retrieve parent submission and dispostion reviewer role name
                Microsoft.Xrm.Sdk.Query.ColumnSet columnSet = new Microsoft.Xrm.Sdk.Query.ColumnSet(
                           new String[] { "av_name", "avtex_dispositionoptionalfilter", "av_submissionid" });

                Entity entity = service.Retrieve(entityName, entityId, columnSet);
                trace.Trace(entity.Id.ToString());
                EntityReference reviewerRole = entity.GetAttributeValue<EntityReference>("avtex_dispositionoptionalfilter");
                trace.Trace("Reviewer Role");
                trace.Trace(reviewerRole.Name ?? "NULL Reviewer Role"); 
                EntityReference submissionRef = entity.GetAttributeValue<EntityReference>("av_submissionid");
                trace.Trace("Submission ID");
                trace.Trace(submissionRef.Id.ToString() ?? "NULL Submission Ref");


                //submission"
                Microsoft.Xrm.Sdk.Query.ColumnSet submissioncColumnSet = new Microsoft.Xrm.Sdk.Query.ColumnSet(
                           new String[] {  "av_name",
                                           "avtex_contractingbranchchiefuserid",
                                           "avtex_contractingofficeruserid",
                                           "avtex_programbranchchiefuserid",
                                           "avtex_tepuserid",
                                           "avtex_costreviewer",
                                           "avtex_ssa",
                                           "avtex_sseb" });

                Entity submission = service.Retrieve(submissionRef.LogicalName, submissionRef.Id, submissioncColumnSet);
                EntityReference reviewerRef = null;


                if (submission != null)
                {
                    if (reviewerRole.Name == "Contracting Branch Chief")
                        reviewerRef = submission.GetAttributeValue<EntityReference>("avtex_contractingbranchchiefuserid");
                    if (reviewerRole.Name == "Contracting Officer")
                        reviewerRef = submission.GetAttributeValue<EntityReference>("avtex_contractingofficeruserid");
                    if (reviewerRole.Name == "Program Branch Chief")
                        reviewerRef = submission.GetAttributeValue<EntityReference>("avtex_programbranchchiefuserid");
                    if (reviewerRole.Name == "TEP Chair")
                        reviewerRef = submission.GetAttributeValue<EntityReference>("avtex_tepuserid");
                    if (reviewerRole.Name == "Cost Reviewer")
                        reviewerRef = submission.GetAttributeValue<EntityReference>("avtex_costreviewer");
                    if (reviewerRole.Name == "SSA")
                        reviewerRef = submission.GetAttributeValue<EntityReference>("avtex_ssa");
                    if (reviewerRole.Name == "SSEB")
                        reviewerRef = submission.GetAttributeValue<EntityReference>("avtex_sseb");

                    //get the user matching the reviewer role and return
                    Reviewer.Set(context, reviewerRef);
                    entity["avtex_reviewerid"] = reviewerRef;
                    service.Update(entity);
                }

            }
            catch (FaultException<OrganizationServiceFault> ex)
            {
                trace.Trace("Execute: " + ex.Message);
                throw new InvalidPluginExecutionException("Execute: " + ex.Detail.Message);
            }
        }
    }
}