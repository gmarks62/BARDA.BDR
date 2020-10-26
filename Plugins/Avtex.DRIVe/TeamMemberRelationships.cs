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
    //Runs on create/update of a team member. Links the team member to the related submission and organization (based on team-member type)
    public class TeamMemberRelationships : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            var tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity entity)
            {
                tracingService.Trace($"TeamMemberRelationships: Begin Execution");

                if(entity.LogicalName != "avtex_submissionteammember")
                {
                    tracingService.Trace($"Entity must be 'Submission Team Member'");
                    return;
                }

                var preImage = (context.PreEntityImages != null && context.PreEntityImages.Contains("preimage")) ? context.PreEntityImages["preimage"] : null;
                if (preImage == null)
                {
                    tracingService.Trace($"Error: Cannot find pre-image");
                }

                EntityReference submission = null;

                if (entity.Contains("avtex_submissionid"))
                {
                    tracingService.Trace($"Related submission found in entity");
                    submission = (EntityReference)entity["avtex_submissionid"];
                }
                else if(preImage != null && preImage.Contains("avtex_submissionid"))
                {
                    tracingService.Trace($"Related submission found in pre-image");
                    submission = (EntityReference)preImage["avtex_submissionid"];
                }

                if (submission == null)
                {
                    tracingService.Trace($"Could not find related submission");
                    return;
                }


                EntityReference organization = null;

                if (entity.Contains("avtex_organizationid"))
                {
                    tracingService.Trace($"Related organization found in entity");
                    organization = (EntityReference)entity["avtex_organizationid"];
                }
                else if (preImage != null && preImage.Contains("avtex_organizationid"))
                {
                    tracingService.Trace($"Related organization found in preimage");
                    organization = (EntityReference)preImage["avtex_organizationid"];
                }

                if (organization == null)
                {
                    tracingService.Trace($"Could not find organization");
                    return;
                }

                EntityReference contact = null;

                if (entity.Contains("avtex_contactid"))
                {
                    tracingService.Trace($"Related contact found in entity");
                    contact = (EntityReference)entity["avtex_contactid"];
                }
                else if (preImage != null && preImage.Contains("avtex_contactid"))
                {
                    tracingService.Trace($"Related contact found in preimage");
                    contact = (EntityReference)preImage["avtex_contactid"];
                }

                if (contact == null)
                {
                    tracingService.Trace($"Could not find contact");
                    return;
                }

                int teamMemberType = -1;

                if (entity.Contains("avtex_internalexternalteammember"))
                {
                    tracingService.Trace($"team member type found in entity");
                    var optionSet = (OptionSetValue)entity["avtex_internalexternalteammember"];
                    teamMemberType = optionSet.Value;
                }
                else if (preImage != null && preImage.Contains("avtex_internalexternalteammember"))
                {
                    tracingService.Trace($"team member type found in preimage");
                    var optionSet = (OptionSetValue)preImage["avtex_internalexternalteammember"];
                    teamMemberType = optionSet.Value;
                }
                tracingService.Trace($"teamMemberType: {teamMemberType}");

                if (teamMemberType == -1)
                {
                    tracingService.Trace($"Could not find team member type");
                    return;
                }
                
                var submissionReference = new EntityReference("avtex_submission", submission.Id);

                Relationship submissionRelationship = null;

                //internal
                if (teamMemberType == 1)
                {
                    tracingService.Trace($"Internal team member relationship for submission");
                    submissionRelationship = new Relationship("av_contact_av_submissioninternalteam");
                }
                else //external
                {
                    tracingService.Trace($"External team member relationship for submission");
                    submissionRelationship = new Relationship("av_contact_av_submissionexternalteam");
                }

                var submissionReferenceCollection = new EntityReferenceCollection
                {
                    submissionReference
                };
                service.Associate("contact", contact.Id, submissionRelationship, submissionReferenceCollection);
                tracingService.Trace($"Created relationship from Contact to Submission");

                //internal team member also gets a relationship to the org
                if (teamMemberType == 1)
                {
                    var orgReference = new EntityReference("account", organization.Id);
                    var relationship = new Relationship("avtex_contact_account_c2org");
                    var referenceCollection = new EntityReferenceCollection
                    {
                        orgReference
                    };
                    service.Associate("contact", contact.Id, relationship, referenceCollection);
                    tracingService.Trace($"Created relationship from Contact to Organization (avtex_contact_account_c2org)");
                }
                tracingService.Trace($"End Trace");
            }
        }
   
    }
}
