
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.ServiceModel;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Messages;

namespace PortalSubmission
{
    public class setReferralSourceOnCreate : IPlugin
    {
        const string portalSubmissionEntityName = "avtex_portalsubmission";

        public void Execute(IServiceProvider serviceProvider)
        {
            // Obtain the execution context from the service provider.
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));

            if (!context.InputParameters.Contains("Target"))
                throw new InvalidPluginExecutionException("Request does not contain Target entity.");
            Entity portalSubmission = context.InputParameters["Target"] as Entity;

            if (portalSubmission == null)
                throw new InvalidPluginExecutionException("Request does not contain Target entity.");

            if (portalSubmission.LogicalName != portalSubmissionEntityName)
            {
                return;
            }
            //Create organization service
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);
            ITracingService tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));

            try
            {
               /* if (portalSubmission.Contains("avtex_clone"))
                {
                    if (portalSubmission.GetAttributeValue<bool>("avtex_clone") == true)
                    {
                        return;
                    }
                }

                /*if (portalSubmission.Contains("avtex_proposaltype"))
                {
                    if (portalSubmission.GetAttributeValue<OptionSetValue>("avtex_proposaltype").Value != 857220003 ) //abstract
                    {
                        return;
                    }
                }
                else
                {
                    return;
                }
                */

                if (portalSubmission.Contains("avtex_primarycontact"))
                {
                    if (portalSubmission["avtex_primarycontact"] != null)
                    {

                        QueryExpression query = new QueryExpression("avtex_referralsource");
                        query.NoLock = true;
                        query.Distinct = true;
                        query.ColumnSet = new ColumnSet("avtex_referralsourcetype", "avtex_referralsourcenote");
                        query.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);
                        query.Criteria.AddCondition("avtex_contact", ConditionOperator.Equal, portalSubmission.GetAttributeValue<EntityReference>("avtex_primarycontact").Id);

                        LinkEntity referralSourceType = query.AddLink("avtex_referralsourcetype", "avtex_referralsourcetype", "avtex_referralsourcetypeid", JoinOperator.Inner);
                        referralSourceType.Columns.AddColumn("avtex_portalsubmissionfield1");
                        referralSourceType.Columns.AddColumn("avtex_portalsubmissionfield2");
                        referralSourceType.EntityAlias = "rt";
                        FilterExpression filter1 = new FilterExpression(LogicalOperator.And);
                        filter1.Conditions.Add(new ConditionExpression("avtex_portalsubmissionfield1", ConditionOperator.NotNull));
                        referralSourceType.LinkCriteria = filter1;

                        EntityCollection referrals = service.RetrieveMultiple(query);
                        tracingService.Trace("Count referrals Records " + referrals.Entities.Count.ToString());
                        string field1 = "";
                        string field2 = "";
                        if (referrals != null)
                        {
                            tracingService.Trace("Referrals not null");
                            if (referrals.Entities.Count > 0)
                            {
                                Entity psToUpdate = new Entity(portalSubmission.LogicalName, portalSubmission.Id);
                                foreach (Entity referral in referrals.Entities)
                                {
                                    field1 = referral.GetAttributeValue<AliasedValue>("rt.avtex_portalsubmissionfield1").Value.ToString();
                                    tracingService.Trace("field 1 " + field1);
                                    field2 = referral.GetAttributeValue<AliasedValue>("rt.avtex_portalsubmissionfield2") != null ? referral.GetAttributeValue<AliasedValue>("rt.avtex_portalsubmissionfield2").Value.ToString() : "";
                                    tracingService.Trace("field 2 " + field2);
                                    psToUpdate[field1] = true;
                                    psToUpdate["avtex_referralsource"] = "OK";
                                    if (!string.IsNullOrEmpty(field2))
                                    {
                                        psToUpdate[field2] = referral.GetAttributeValue<string>("avtex_referralsourcenote");
                                    }
                                }
                                tracingService.Trace("ready to update");
                                service.Update(psToUpdate);
                            }
                        }
                    }
                }
            }
            catch (FaultException<OrganizationServiceFault> ex)
            {
                tracingService.Trace("setReferralSourceOnCreate: {0}", ex.ToString());
                throw new InvalidPluginExecutionException("An error occurred in the Portal Submission - setReferralSourceOnCreate plug-in.", ex);
            }

            catch (Exception ex)
            {
                tracingService.Trace("setReferralSourceOnCreate: {0}", ex.ToString());
                throw;
            }
        }
    }
}
