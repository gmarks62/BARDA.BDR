using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Workflow;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Activities;
using System.Collections.Generic;

namespace LotRecalculateReallocationSummary
{
    public class LotRecalculateReallocationSummaryActivity : CodeActivity
    {
        protected override void Execute(CodeActivityContext executionContext)
        {
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                // 6358 Fetch target columns to skip them  in case they have data. Last line
                Entity entity = service.Retrieve(context.PrimaryEntityName, context.PrimaryEntityId, new ColumnSet(new string[] { "avtex_quantityinlot",
                    "avtex_treatmentcoursesinlot", "avtex_dosesinlot",
                    "avtex_quantityshipped", "avtex_quantityreallocated", "avtex_totalquanityreallocateddeductrollup", "avtex_treatmentcoursesshipped", "avtex_treatmentcoursesreallocated", "avtex_totaltreatmentcoursesreallocateddeduct", "avtex_shippedquantityrollup", "avtex_totaldosesreallocatedrollup", "avtex_totaldosesreallocateddeductrollup"
                }));

                List<string> columnsToInit = new List<string>();
                tracer.Trace("Init avtex_quantityinlot");
                columnsToInit = new List<string>();
                columnsToInit.Add("avtex_quantityshipped");
                columnsToInit.Add("avtex_quantityreallocated");
                columnsToInit.Add("avtex_totalquanityreallocateddeductrollup");
                if (entity.Contains("avtex_quantityinlot") && entity.GetAttributeValue<int>("avtex_quantityinlot") >= 0)
                {
                    foreach (var singleColumn in columnsToInit)
                    {
                        if (!entity.Contains(singleColumn))
                        {
                            entity[singleColumn] = 0;
                        }
                    }
                }
                else
                {

                    foreach (var singleColumn in columnsToInit)
                    {

                        entity[singleColumn] = null;

                    }
                }
                tracer.Trace("Init avtex_treatmentcoursesinlot");
                columnsToInit = new List<string>();
                columnsToInit.Add("avtex_treatmentcoursesshipped");
                columnsToInit.Add("avtex_treatmentcoursesreallocated");
                columnsToInit.Add("avtex_totaltreatmentcoursesreallocateddeduct");
                if (entity.Contains("avtex_treatmentcoursesinlot") && entity.GetAttributeValue<int>("avtex_treatmentcoursesinlot") >= 0)
                {
                    foreach (var singleColumn in columnsToInit)
                    {
                        if (!entity.Contains(singleColumn))
                        {
                            entity[singleColumn] = 0;
                        }
                    }
                }
                else
                {
                    foreach (var singleColumn in columnsToInit)
                    {

                        entity[singleColumn] = null;

                    }
                }
                tracer.Trace("Iinit avtex_dosesinlot");
                columnsToInit = new List<string>();
                columnsToInit.Add("avtex_shippedquantityrollup");
                columnsToInit.Add("avtex_totaldosesreallocatedrollup");
                columnsToInit.Add("avtex_totaldosesreallocateddeductrollup");
                if (entity.Contains("avtex_dosesinlot") && entity.GetAttributeValue<int>("avtex_dosesinlot") >= 0)
                {
                    foreach (var singleColumn in columnsToInit)
                    {
                        if (!entity.Contains(singleColumn))
                        {
                            entity[singleColumn] = 0;
                        }
                    }
                }
                else
                {
                    foreach (var singleColumn in columnsToInit)
                    {

                        entity[singleColumn] = null;

                    }
                }
                service.Update(entity);
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }
    }
}