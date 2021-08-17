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
    public class setCurrentFundingOnCreate : IPlugin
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
                if (portalSubmission.Contains("avtex_clone"))
                {
                    if (portalSubmission.GetAttributeValue<bool>("avtex_clone") == true)
                    {
                        return;
                    }
                }


                if (portalSubmission.Contains("avtex_proposaltype"))
                {
                    if (portalSubmission.GetAttributeValue<OptionSetValue>("avtex_proposaltype").Value != 857220003) //abstract
                    {
                        return;
                    }
                }
                else
                {
                    return;
                }

                if (portalSubmission.Contains("avtex_organization"))
                {
                    if (portalSubmission["avtex_organization"] != null)
                    {

                        QueryExpression query = new QueryExpression("avtex_existingfederalfunding");
                        query.NoLock = true;
                        query.Distinct = true;
                        query.ColumnSet = new ColumnSet(true);
                        query.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);
                        query.Criteria.AddCondition("avtex_organizationid", ConditionOperator.Equal, portalSubmission.GetAttributeValue<EntityReference>("avtex_organization").Id);

                        LinkEntity fundingType = query.AddLink("avtex_federalfundingtype", "avtex_federalfundingtypeid", "avtex_federalfundingtypeid", JoinOperator.Inner);
                        fundingType.Columns.AddColumn("avtex_portalsubmissionfield");
                        fundingType.Columns.AddColumn("avtex_portalsubmissiontextfield");
                        fundingType.Columns.AddColumn("avtex_existingfundingtextfield");
                        fundingType.EntityAlias = "ft";

                        LinkEntity fundingSubType = query.AddLink("avtex_federalfundingsubtype", "avtex_federalfundingsubtypeid", "avtex_federalfundingsubtypeid", JoinOperator.LeftOuter);
                        fundingSubType.Columns.AddColumn("avtex_portalsubmissionfield");
                        fundingSubType.Columns.AddColumn("avtex_portalsubmissiontextfield");
                        fundingSubType.Columns.AddColumn("avtex_existingfundingtextfield");
                        fundingSubType.EntityAlias = "fst";

                        EntityCollection fundings = service.RetrieveMultiple(query);
                        tracingService.Trace("Count funding sources " + fundings.Entities.Count.ToString());
                        string field1 = "";
                        string field2 = "";
                        string textField1 = "";
                        string sourceTextField1 = "";
                        string textField2 = "";
                        string sourceTextField2 = "";
                        bool update = false;
                        if (fundings != null)
                        {
                            tracingService.Trace("Funding sources not null");
                            if (fundings.Entities.Count > 0)
                            {
                                Entity psToUpdate = new Entity(portalSubmission.LogicalName, portalSubmission.Id);
                                foreach (Entity funding in fundings.Entities)
                                {
                                    field1 = funding.GetAttributeValue<AliasedValue>("ft.avtex_portalsubmissionfield") != null ? funding.GetAttributeValue<AliasedValue>("ft.avtex_portalsubmissionfield").Value.ToString() : "";
                                    tracingService.Trace("field 1 " + field1);
                                    field2 = funding.GetAttributeValue<AliasedValue>("fst.avtex_portalsubmissionfield") != null ? funding.GetAttributeValue<AliasedValue>("fst.avtex_portalsubmissionfield").Value.ToString() : "";
                                    tracingService.Trace("field 2 " + field2);

                                    textField1 = funding.GetAttributeValue<AliasedValue>("ft.avtex_portalsubmissiontextfield") != null ? funding.GetAttributeValue<AliasedValue>("ft.avtex_portalsubmissiontextfield").Value.ToString() : "";
                                    tracingService.Trace("TextField1 " + textField1);
                                    sourceTextField1 = funding.GetAttributeValue<AliasedValue>("ft.avtex_existingfundingtextfield") != null ? funding.GetAttributeValue<AliasedValue>("ft.avtex_existingfundingtextfield").Value.ToString() : "";
                                    tracingService.Trace("SourceTextField1 " + sourceTextField1);

                                    textField2 = funding.GetAttributeValue<AliasedValue>("fst.avtex_portalsubmissiontextfield") != null ? funding.GetAttributeValue<AliasedValue>("fst.avtex_portalsubmissiontextfield").Value.ToString() : "";
                                    tracingService.Trace("TextField2 " + textField2);
                                    sourceTextField2 = funding.GetAttributeValue<AliasedValue>("fst.avtex_existingfundingtextfield") != null ? funding.GetAttributeValue<AliasedValue>("fst.avtex_existingfundingtextfield").Value.ToString() : "";
                                    tracingService.Trace("SourceTextField2 " + sourceTextField2);

                                    if (!string.IsNullOrEmpty(field1))
                                    {
                                        psToUpdate[field1] = true;
                                        update = true;
                                    }
                                    if (!string.IsNullOrEmpty(field2))
                                    {
                                        psToUpdate[field2] = true;
                                        update = true;
                                    }

                                    if (!string.IsNullOrEmpty(textField1) && !string.IsNullOrEmpty(sourceTextField1))
                                    {
                                        tracingService.Trace("Write TextField1 and sourceTextField1");
                                        if (funding.Contains(sourceTextField1) && funding[sourceTextField1] != null)
                                        {
                                            tracingService.Trace("sourceTextField1 value" + funding[sourceTextField1]);
                                            psToUpdate[textField1] = funding[sourceTextField1];
                                            update = true;
                                        }
                                    }

                                    if (!string.IsNullOrEmpty(textField2) && !string.IsNullOrEmpty(sourceTextField2))
                                    {
                                        tracingService.Trace("Write TextField2 and sourceTextField2");
                                        if (funding.Contains(sourceTextField2) && funding[sourceTextField2] != null)
                                        {
                                            tracingService.Trace("sourceTextField2 value" + funding[sourceTextField2]);
                                            psToUpdate[textField2] = funding[sourceTextField2];
                                            update = true;
                                        }
                                    }

                                }
                                tracingService.Trace("ready to update");
                                if (update)
                                {
                                    psToUpdate["avtex_fundingsource"] = "OK";
                                    service.Update(psToUpdate);
                                }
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

