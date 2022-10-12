using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;

namespace GetDatediffActivity
{
    public class GetDatediff : CodeActivity
    {
        #region Input parameters

        [Input("Start Date")]
        [RequiredArgument]
        public InArgument<DateTime> StartDate { get; set; }

        [Input("End Date")]
        [RequiredArgument]
        public InArgument<DateTime> EndDate { get; set; }

        [Input("D for Days, H for Hours, M for Minutes")]
        [RequiredArgument]
        public InArgument<string> Type { get; set; }

        #endregion

        #region Output parameters

        [Output("Date Difference")]
        public OutArgument<Double> DateDifference { get; set; }

        [Output("Error Message")]
        public OutArgument<string> ErrorMessage { get; set; }

        #endregion
        protected override void Execute(CodeActivityContext executionContext)
        {
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                string errorMessage = "";
                string operationType = this.Type.Get(executionContext).ToLowerInvariant();
                if (operationType == "d" || operationType == "m" || operationType == "h")
                {
                    DateTime fromDate = this.StartDate.Get(executionContext);
                    DateTime toDate = this.EndDate.Get(executionContext);
                    if (DateTime.Compare(fromDate, toDate) <= 0)
                    {
                        Double difference = 0;
                        switch (operationType)
                        {
                            case "d":
                                difference = toDate.Subtract(fromDate).TotalDays;
                                break;
                            case "h":
                                difference = toDate.Subtract(fromDate).TotalHours;
                                break;
                            case "m":
                                difference = toDate.Subtract(fromDate).TotalMinutes;
                                break;
                        }
                        this.DateDifference.Set(executionContext, difference);
                    }
                    else
                    {
                        errorMessage = "Start Date cannot be later than End Date.";
                    }
                }
                else
                {
                    errorMessage = "Invalid operation type passed. Please review your workflow.";
                }
                if (!string.IsNullOrEmpty(errorMessage))
                {
                    this.ErrorMessage.Set(executionContext, errorMessage);
                }
            }
            catch (Exception ex)
            {
                this.ErrorMessage.Set(executionContext, ex.Message);
            }
        }
    }
}