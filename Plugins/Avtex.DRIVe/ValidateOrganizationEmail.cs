using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace Avtex.DRIVe
{
    /*
     * This plugin ensures that a provided organization email begins with "@"
     */
    public class ValidateOrganizationEmail : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            var tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity entity)
            {
                tracingService.Trace($"Begin Execution");

                if(context.Depth > 1)
                {
                    tracingService.Trace($"Depth is {context.Depth}. exiting");
                    return;
                }

                tracingService.Trace($"Depth: {context.Depth}");

                if(entity.LogicalName != "avtex_organizationemailaddress")
                {
                    tracingService.Trace($"Entity must be 'avtex_organizationemailaddress'");
                    return;
                }

                if(!entity.Contains("avtex_name"))
                {
                    tracingService.Trace($"Entity does not contain avtex_name");
                    return;
                }

                tracingService.Trace($"avtex_name: {entity["avtex_name"]}");

                var providedEmail = ((string)entity["avtex_name"]).ToLower();

                if(!providedEmail.StartsWith("@"))
                {
                    tracingService.Trace($"avtex_name does not start with @");
                    throw new InvalidPluginExecutionException("Email domain must start with '@'");
                }

                var query = new QueryExpression
                {
                    EntityName = "avtex_restrictedemaildomain",
                    NoLock = true,
                    ColumnSet = new ColumnSet(false)
                };

                query.Criteria = new FilterExpression();
                query.Criteria.AddCondition("avtex_name", ConditionOperator.Like, providedEmail);
                var data = service.RetrieveMultiple(query).Entities;

                if(data?.Count > 0)
                {
                    tracingService.Trace($"avtex_name matches a restricted domain");
                    throw new InvalidPluginExecutionException("The provided email domain is restricted");
                }


                tracingService.Trace($"end plugin execution");
            }
        }
    }
}
