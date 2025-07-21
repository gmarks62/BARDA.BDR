using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Crm.Sdk.Messages;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Submission
{
    public class SubmissionPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public SubmissionPlugin(string unsecureConfig, string secureConfig)
        {
            _secureConfig = secureConfig;
            _unsecureConfig = unsecureConfig;
        }
        #endregion
        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracer = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);

            try
            {
                if (context.Depth > 4)
                {
                    //avoid endless loop
                    tracer.Trace("Excessive Depth: {0}", context.Depth);
                    return;
                }
                tracer.Trace("Entered submission plugin. {0} - Depth: {1} Message: {2} Stage :{3}", DateTime.Now.ToLocalTime(), context.Depth, context.MessageName, context.Stage);

                Entity entity = new Entity();
                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
                {
                    tracer.Trace("Target input parameter received");
                    entity = (Entity)context.InputParameters["Target"];
                    //// FOR DEBUGGING
                    //foreach (var singleAttribute in entity.Attributes)
                    //{
                    //    tracer.Trace("{0}:{1}", singleAttribute.Key, singleAttribute.Value);
                    //}
                    //// END DEBUGGING
                }
                Entity preimage = new Entity();
                tracer.Trace("About to start processing");
                if (context.Stage == (int)PluginStages.PreOperation && context.MessageName == "Create")
                {
                    tracer.Trace("PRE CREATE");
                    if (entity.Contains("avtex_solicitationtype"))
                    {
                        tracer.Trace("Solicitation Type found");
                        // Task 778
                        FilterExpression filterBySolicitationType = new FilterExpression();
                        filterBySolicitationType.AddCondition("statecode", ConditionOperator.Equal, 0);
                        filterBySolicitationType.AddCondition("avtex_solicitationtype", ConditionOperator.Equal, entity.GetAttributeValue<OptionSetValue>("avtex_solicitationtype").Value);
                        if (entity.Contains("avtex_proposaltype"))
                        {
                            filterBySolicitationType.AddCondition("avtex_proposaltype", ConditionOperator.Equal, entity.GetAttributeValue<OptionSetValue>("avtex_proposaltype").Value);
                        }
                        var possibleSubmissionTypes = FilterValidityRange(FetchMultipleRecords("av_submissiontype", filterBySolicitationType, new ColumnSet(new string[] { "av_validfrom", "av_validuntil", "av_name" }), service),
                                    "av_validfrom",
                                    "av_validuntil",
                                    tracer);
                        if (possibleSubmissionTypes.Count() > 0)
                        {
                            tracer.Trace("Submission type found");
                            entity["av_submissiontypeid"] = new EntityReference() { Id = possibleSubmissionTypes[0].Id, LogicalName = "av_submissiontype" };


                            // 2049 - Populate associated users based on AOI
                            // 2104 - Added exclusion for 'EZ BAA (Full Proposal)'
                            if (entity.Contains("avtex_areaofinterest") && possibleSubmissionTypes[0].GetAttributeValue<string>("av_name") != "EZ BAA (Full Proposal)")
                            {
                                // 6372 & 6371 New backup roles added (2nd line)
                                // 9453 Added avtex_ssabackup - Also deprecated branch for rettired submission types
                                var associatedAOI = service.Retrieve(entity.GetAttributeValue<EntityReference>("avtex_areaofinterest").LogicalName,
                                    entity.GetAttributeValue<EntityReference>("avtex_areaofinterest").Id,
                                    new ColumnSet(new string[] { "avtex_contractbranchchief", "avtex_programbranchchief", "avtex_ssa", "avtex_programofficerid",
                                    "avtex_programbranchchiefdesigneebackup", "avtex_programofficerbackup","avtex_ssabackup"
                                    }));
                                //tracer.Trace("AOI found {0} - Listing Submission Type attributes ...", associatedAOI.Id);
                                //// FOR DEBUGGING
                                //foreach (var singleAttribute in possibleSubmissionTypes[0].Attributes)
                                //{
                                //    tracer.Trace("{0}:{1}", singleAttribute.Key, singleAttribute.Value);
                                //}
                                //// END DEBUGGING
                                //tracer.Trace("Listing AOI .......................................");
                                //// FOR DEBUGGING
                                //foreach (var singleAttribute in associatedAOI.Attributes)
                                //{
                                //    tracer.Trace("{0}:{1}", singleAttribute.Key, singleAttribute.Value);
                                //}
                                //// END DEBUGGING

                                switch (possibleSubmissionTypes[0].GetAttributeValue<string>("av_name"))
                                {
                                    case "EZ BAA (Abstract)":
                                        context.SharedVariables.Add("InheritedProgramBranchChief", associatedAOI.GetAttributeValue<EntityReference>("avtex_programbranchchief"));
                                        context.SharedVariables.Add("InheritedSSA", associatedAOI.GetAttributeValue<EntityReference>("avtex_ssa"));
                                        context.SharedVariables.Add("InheritedProgramOfficer", associatedAOI.GetAttributeValue<EntityReference>("avtex_programofficerid"));// 3366
                                        context.SharedVariables.Add("InheritedProgramBranchChiefBackup", associatedAOI.GetAttributeValue<EntityReference>("avtex_programbranchchiefdesigneebackup"));// 6372
                                        context.SharedVariables.Add("InheritedProgramOfficerBackup", associatedAOI.GetAttributeValue<EntityReference>("avtex_programofficerbackup")); // 6371
                                        context.SharedVariables.Add("InheritedSSABackup", associatedAOI.GetAttributeValue<EntityReference>("avtex_ssabackup"));// 9453
                                        break;
                                    //case "BAA (Full Proposal)":
                                    //case "BAA (White Paper)":
                                    //    context.SharedVariables.Add("InheritedProgramBranchChief", associatedAOI.GetAttributeValue<EntityReference>("avtex_programbranchchief"));
                                    //    context.SharedVariables.Add("InheritedSSA", associatedAOI.GetAttributeValue<EntityReference>("avtex_ssa"));
                                    //    context.SharedVariables.Add("InheritedSSEB", associatedAOI.GetAttributeValue<EntityReference>("avtex_programbranchchief"));
                                    //    context.SharedVariables.Add("InheritedContractBranchChief", associatedAOI.GetAttributeValue<EntityReference>("avtex_contractbranchchief"));
                                    //    context.SharedVariables.Add("InheritedProgramOfficer", associatedAOI.GetAttributeValue<EntityReference>("avtex_programofficerid")); // 4206
                                    //    context.SharedVariables.Add("InheritedProgramBranchChiefBackup", associatedAOI.GetAttributeValue<EntityReference>("avtex_programbranchchiefdesigneebackup"));// 6372
                                    //    context.SharedVariables.Add("InheritedProgramOfficerBackup", associatedAOI.GetAttributeValue<EntityReference>("avtex_programofficerbackup")); // 6371
                                    //    break;
                                    case "BAA (Market Research Abstract)":
                                    case "BAA (Proposal)":
                                        context.SharedVariables.Add("InheritedProgramBranchChief", associatedAOI.GetAttributeValue<EntityReference>("avtex_programbranchchief"));
                                        context.SharedVariables.Add("InheritedSSA", associatedAOI.GetAttributeValue<EntityReference>("avtex_ssa"));
                                        context.SharedVariables.Add("InheritedSSEB", associatedAOI.GetAttributeValue<EntityReference>("avtex_programbranchchief"));
                                        context.SharedVariables.Add("InheritedContractBranchChief", associatedAOI.GetAttributeValue<EntityReference>("avtex_contractbranchchief"));
                                        context.SharedVariables.Add("InheritedProgramOfficer", associatedAOI.GetAttributeValue<EntityReference>("avtex_programofficerid")); // 4206
                                        context.SharedVariables.Add("InheritedProgramBranchChiefBackup", associatedAOI.GetAttributeValue<EntityReference>("avtex_programbranchchiefdesigneebackup"));//7477
                                        context.SharedVariables.Add("InheritedProgramOfficerBackup", associatedAOI.GetAttributeValue<EntityReference>("avtex_programofficerbackup")); // 7432
                                        context.SharedVariables.Add("InheritedSSABackup", associatedAOI.GetAttributeValue<EntityReference>("avtex_ssabackup"));// 9453
                                        break;
                                }
                                tracer.Trace("AOI Available");
                            }
                        }
                    }
                    // 2235
                    if (entity.Contains("avtex_whitepaper") && entity["avtex_whitepaper"] != null)
                    {
                        tracer.Trace("Whitepaper found");
                        var whitepaper = service.Retrieve("av_submission", entity.GetAttributeValue<EntityReference>("avtex_whitepaper").Id, new ColumnSet(new string[] { "avtex_submissionid", "avtex_submissionsequenceid" }));
                        if (whitepaper.Contains("avtex_submissionsequenceid") && whitepaper.Contains("avtex_submissionid"))
                        {
                            tracer.Trace("whitepaper has sequence number");
                            //5400
                            var submissionSuffix = "F";
                            var submissionType = service.Retrieve("av_submissiontype", entity.GetAttributeValue<EntityReference>("av_submissiontypeid").Id,
                                new ColumnSet(new string[] { "av_name" }));
                            var submissionTypeName = submissionType.GetAttributeValue<string>("av_name");
                            if (submissionTypeName == "BAA (Proposal)")
                                submissionSuffix = "P";
                            //5400

                            //entity["avtex_submissionid"] = string.Format("{0}-F", whitepaper.GetAttributeValue<string>("avtex_submissionid"));//5400
                            entity["avtex_submissionid"] = string.Format("{0}-{1}", whitepaper.GetAttributeValue<string>("avtex_submissionid"), submissionSuffix);//5400
                            entity["avtex_submissionsequenceid"] = whitepaper.GetAttributeValue<EntityReference>("avtex_submissionsequenceid");
                        }
                    }
                    // end 2235
                    // 5695
                    if (entity.Contains("av_submissiontypeid"))
                    {
                        // associate BPF
                        FilterExpression filterWorkflowTemplate = new FilterExpression();
                        filterWorkflowTemplate.AddCondition("av_submissiontypeid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("av_submissiontypeid").Id);
                        filterWorkflowTemplate.AddCondition("av_displayorder", ConditionOperator.Equal, 1);
                        filterWorkflowTemplate.AddCondition("statecode", ConditionOperator.Equal, 0);
                        List<Entity> firstDisposition = FilterValidityRange(FetchMultipleRecords("av_workflowtemplate", filterWorkflowTemplate, new ColumnSet(new string[] { "av_workflowid", "av_processstageid" }), service),
                            "av_validfrom", "av_validuntil", tracer);
                        if (firstDisposition.Count() > 0)
                        {
                            entity["processid"] = firstDisposition[0].GetAttributeValue<EntityReference>("av_workflowid").Id;
                            entity["stageid"] = firstDisposition[0].GetAttributeValue<EntityReference>("av_processstageid").Id;
                        }
                    }
                    // end 5695
                    // 10659
                    if (entity.Contains("avtex_federalopportunityid") && entity["avtex_federalopportunityid"] != null)
                    {
                        Entity federalOpportunityRecord = service.Retrieve("avtex_federalopportunity", entity.GetAttributeValue<EntityReference>("avtex_federalopportunityid").Id, 
                            new ColumnSet(new string[] { "avtex_opportunitytypeid", "avtex_contractingofficerbackupid", "avtex_contractingofficerid", 
                                "avtex_contractspecialistbackupid" , "avtex_contractspecialistid", "avtex_programpocbackupid", "avtex_programpocid"}));
                        if (federalOpportunityRecord.Contains("avtex_opportunitytypeid") && federalOpportunityRecord["avtex_opportunitytypeid"] != null)
                        {
                            Entity opportunityTypeRecord = service.Retrieve("avtex_opportunitytype", federalOpportunityRecord.GetAttributeValue<EntityReference>("avtex_opportunitytypeid").Id, new ColumnSet(new string[] { "avtex_opportunitytype" }));
                            if (opportunityTypeRecord.Contains("avtex_opportunitytype") && opportunityTypeRecord["avtex_opportunitytype"] != null)
                            {
                                FilterExpression filterFedSubmissionType = new FilterExpression();
                                filterFedSubmissionType.AddCondition("statecode", ConditionOperator.Equal, 0);// active
                                filterFedSubmissionType.AddCondition("av_name", ConditionOperator.Equal, opportunityTypeRecord.GetAttributeValue<string>("avtex_opportunitytype"));
                                var fedSubmissionTypeRecord = FetchMultipleRecords("av_submissiontype", filterFedSubmissionType, new ColumnSet(new string[] { "av_submissiontypeid", "av_name" }), service).FirstOrDefault();
                                if (fedSubmissionTypeRecord != null)
                                {
                                    entity["av_submissiontypeid"] = new EntityReference()
                                    {
                                        Id = fedSubmissionTypeRecord.Id,
                                        LogicalName = fedSubmissionTypeRecord.LogicalName
                                    };
                                    // Populate Shared Variables
                                    context.SharedVariables.Add("InheritedProgramPOC", federalOpportunityRecord.GetAttributeValue<EntityReference>("avtex_programpocid"));
                                    if (federalOpportunityRecord.Contains("avtex_programpocbackupid"))
                                    {
                                        tracer.Trace("Contains avtex_programpocbackupid");
                                        context.SharedVariables.Add("InheritedProgramPOCBackup", federalOpportunityRecord.GetAttributeValue<EntityReference>("avtex_programpocbackupid")); 
                                    }
                                    context.SharedVariables.Add("InheritedContractingSpecialist", federalOpportunityRecord.GetAttributeValue<EntityReference>("avtex_contractspecialistid"));
                                    if (federalOpportunityRecord.Contains("avtex_contractspecialistbackupid"))
                                    {
                                        tracer.Trace("Contains avtex_contractspecialistbackupid");
                                        context.SharedVariables.Add("InheritedContractingSpecialistBackup", federalOpportunityRecord.GetAttributeValue<EntityReference>("avtex_contractspecialistbackupid"));
                                    }
                                    context.SharedVariables.Add("InheritedContractingOfficer", federalOpportunityRecord.GetAttributeValue<EntityReference>("avtex_contractingofficerid"));
                                    if (federalOpportunityRecord.Contains("avtex_contractingofficerbackupid"))
                                    {
                                        tracer.Trace("Contains avtex_contractingofficerbackupid");
                                        context.SharedVariables.Add("InheritedContractingOfficerBackup", federalOpportunityRecord.GetAttributeValue<EntityReference>("avtex_contractingofficerbackupid"));
                                    }
                                    context.SharedVariables.Add("RFI_RFP_RTOR_Name", fedSubmissionTypeRecord.GetAttributeValue<string>("av_name"));
                                    // Add BPF based on 
                                    string rxBusinessProcessFlow = "";
                                    switch (fedSubmissionTypeRecord.GetAttributeValue<string>("av_name"))
                                    {
                                        case "RFI":
                                            rxBusinessProcessFlow = "Submission - RFI BPF";
                                            break;
                                        case "RFP":
                                            rxBusinessProcessFlow = "Submission - RFP BPF";
                                            break;
                                        case "RTOR":
                                            rxBusinessProcessFlow = "Submission - RTOR BPF";
                                            break;
                                    }
                                    if (!string.IsNullOrEmpty(rxBusinessProcessFlow))
                                    {
                                        FilterExpression filterBpf = new FilterExpression();
                                        filterBpf.AddCondition("name", ConditionOperator.Equal, rxBusinessProcessFlow);
                                        filterBpf.AddCondition("type", ConditionOperator.Equal, 1);// published
                                        var rxBusinessProcessFlowRecord = FetchMultipleRecords("workflow", filterBpf, new ColumnSet(new string[] { "uniquename" }), service).FirstOrDefault();
                                        tracer.Trace($"BPF found: {rxBusinessProcessFlowRecord.Id}");
                                        if (rxBusinessProcessFlowRecord != null)
                                        {
                                            // Get process stage for curent BPF
                                            FilterExpression filterrxStage = new FilterExpression();
                                            filterrxStage.AddCondition("processid", ConditionOperator.Equal, rxBusinessProcessFlowRecord.Id);
                                            var rxBusinessProcessFlowStageRecord = FetchMultipleRecords("processstage", filterrxStage, new ColumnSet(new string[] { "processstageid" }), service).FirstOrDefault();
                                            if (rxBusinessProcessFlowStageRecord != null)
                                            {
                                                // set current stage on Submission
                                                entity["processid"] = rxBusinessProcessFlowRecord.Id;
                                                entity["stageid"] = rxBusinessProcessFlowStageRecord.Id;
                                            }
                                        }
                                    }
                                    //
                                }
                            }
                        }
                    }
                    // end 10659
                }

                if (context.Stage == (int)PluginStages.PostOperation && context.MessageName == "Create")
                {
                    tracer.Trace("POST CREATE");
                    string submissionTypeName = "";
                    // Submission Type
                    if (entity.Contains("av_submissiontypeid"))
                    {
                        tracer.Trace("SubmissionTypeId found");
                        CloneWorkflowSteps(entity, service, tracer, context);
                        tracer.Trace("Workflow Steps successfully cloned.");
                        // 1581 If abstract, then create Abstract Assignment record for members of Contracting Group
                        // 1562 Changed team
                        // get Abstract submission ID
                        var associatedType = service.Retrieve("av_submissiontype", entity.GetAttributeValue<EntityReference>("av_submissiontypeid").Id,
                            new ColumnSet(new string[] { "av_name" }));
                        // RF/RT changes - 10659
                        if (associatedType.Contains("av_name"))
                        {
                            submissionTypeName = associatedType.GetAttributeValue<string>("av_name");
                            tracer.Trace("Processing submission of type '{0}'", submissionTypeName);
                        }
                        
                        if (submissionTypeName == "EZ BAA (Abstract)")
                        {
                            string concatenatedDescription = "";
                            // Populate fields for description

                            if (entity.Contains("avtex_organizationid"))
                            {
                                string companyName = service.Retrieve("account",
                                    entity.GetAttributeValue<EntityReference>("avtex_organizationid").Id,
                                    new ColumnSet(new string[] { "name" })).GetAttributeValue<string>("name");
                                concatenatedDescription += string.Format("Company: {0}", companyName);
                            }
                            if (entity.Contains("avtex_areaofinterest"))
                            {
                                string areaOfInterestName = service.Retrieve("avtex_focusarea",
                                    entity.GetAttributeValue<EntityReference>("avtex_areaofinterest").Id,
                                    new ColumnSet(new string[] { "avtex_name" })).GetAttributeValue<string>("avtex_name");
                                if (!string.IsNullOrEmpty(concatenatedDescription))
                                {
                                    concatenatedDescription += Environment.NewLine;
                                }
                                concatenatedDescription += string.Format("Area of Interest: {0}", areaOfInterestName);
                            }
                            // get team id
                            FilterExpression filterTeam = new FilterExpression();
                            // per 3350 new requirements, no AbstractAssignment for 'Contracting Group'
                            //filterTeam.AddCondition("name", ConditionOperator.Equal, "Contracting Group");
                            //var complianceTeam = FetchMultipleRecords("team", filterTeam, new ColumnSet(false), service).FirstOrDefault();
                            //if (complianceTeam != null)
                            //{
                            //    Entity newAbstractAssignment = new Entity("avtex_abstractassignment");
                            //    newAbstractAssignment["ownerid"] = new EntityReference() { LogicalName = "team", Id = complianceTeam.Id };
                            //    newAbstractAssignment["subject"] = string.Format("Pending Abstract Submission Assignment: '{0}'", entity.GetAttributeValue<string>("av_name"));
                            //    newAbstractAssignment["description"] = concatenatedDescription;
                            //    newAbstractAssignment["regardingobjectid"] = new EntityReference() { LogicalName = context.PrimaryEntityName, Id = context.PrimaryEntityId };
                            //    service.Create(newAbstractAssignment);
                            //}
                            // 3349 (3384)
                            // reset filter
                            filterTeam = new FilterExpression();
                            filterTeam.AddCondition("name", ConditionOperator.Equal, "DRIVe - Contract Specialist");
                            var complianceTeam = FetchMultipleRecords("team", filterTeam, new ColumnSet(false), service).FirstOrDefault();
                            if (complianceTeam != null)
                            {
                                Entity newAbstractAssignment = new Entity("avtex_abstractassignment");
                                newAbstractAssignment["ownerid"] = new EntityReference() { LogicalName = "team", Id = complianceTeam.Id };
                                newAbstractAssignment["subject"] = string.Format("Pending Contract Specialist Abstract Submission Assignment: '{0}'", entity.GetAttributeValue<string>("av_name"));
                                newAbstractAssignment["description"] = concatenatedDescription;
                                newAbstractAssignment["regardingobjectid"] = new EntityReference() { LogicalName = context.PrimaryEntityName, Id = context.PrimaryEntityId };
                                service.Create(newAbstractAssignment);
                            }
                            // end 3349 (3384)
                            //3350
                            filterTeam = new FilterExpression();
                            filterTeam.AddCondition("name", ConditionOperator.Equal, "DRIVe - Contracting Officer");
                            complianceTeam = FetchMultipleRecords("team", filterTeam, new ColumnSet(false), service).FirstOrDefault();
                            if (complianceTeam != null)
                            {
                                Entity newAbstractAssignment = new Entity("avtex_abstractassignment");
                                newAbstractAssignment["ownerid"] = new EntityReference() { LogicalName = "team", Id = complianceTeam.Id };
                                newAbstractAssignment["subject"] = string.Format("Pending Contracting Officer Abstract Submission Assignment: '{0}'", entity.GetAttributeValue<string>("av_name"));
                                newAbstractAssignment["description"] = concatenatedDescription;
                                newAbstractAssignment["regardingobjectid"] = new EntityReference() { LogicalName = context.PrimaryEntityName, Id = context.PrimaryEntityId };
                                service.Create(newAbstractAssignment);
                            }
                            // end 3350
                        }
                        // end 1581
                    }
                    // #2104 Exception for EZBAA / Full Proposal
                    bool createCOIandSubmissionAssignment = true;
                    if (submissionTypeName == "EZ BAA (Full Proposal)")
                    {
                        createCOIandSubmissionAssignment = false;
                        // 9154
                        // Loop thru Abstract Technical Reviews
                        FilterExpression filterAbstractTechnicalReviews = new FilterExpression();
                        if (entity.Contains("avtex_whitepaper") && entity["avtex_whitepaper"] != null)
                        {
                            filterAbstractTechnicalReviews.AddCondition("statecode", ConditionOperator.Equal, 0);
                        filterAbstractTechnicalReviews.AddCondition("avtex_submissionid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("avtex_whitepaper").Id);
                        List<Entity> relateAbstractTechReviews = FetchMultipleRecords("avtex_abstracttechnicalreview", filterAbstractTechnicalReviews, new ColumnSet(new string[] { "avtex_name", "ownerid", "avtex_externalreviewerreadonlyid" }), service);
                            foreach (var singleAbstractTechReview in relateAbstractTechReviews)
                            {
                                Entity newFullProposalTechnicalReview = new Entity("avtex_fullproposaltechnicalreview");
                                newFullProposalTechnicalReview.Attributes.Add("avtex_submissionid", new EntityReference() { LogicalName = "av_submission", Id = context.PrimaryEntityId });
                                newFullProposalTechnicalReview.Attributes.Add("ownerid", new EntityReference() { LogicalName = "systemuser", Id = singleAbstractTechReview.GetAttributeValue<EntityReference>("ownerid").Id });
                                newFullProposalTechnicalReview.Attributes.Add("avtex_name", string.Format("Full Proposal Review - {0}", entity.GetAttributeValue<string>("av_name")));
                                //9458
                                if (singleAbstractTechReview.Contains("avtex_externalreviewerreadonlyid") && singleAbstractTechReview["avtex_externalreviewerreadonlyid"] != null)
                                {
                                    newFullProposalTechnicalReview["avtex_contactreadonlyid"] = new EntityReference() { LogicalName = "contact", Id = singleAbstractTechReview.GetAttributeValue<EntityReference>("avtex_externalreviewerreadonlyid").Id };
                                }
                                var newFullProposalTechReviewId = service.Create(newFullProposalTechnicalReview);
                            }
                        // Loop thru users with access to Submission (all reviewers in av_workflowstepassignment)
                        FilterExpression filterAbstractReviewers = new FilterExpression();
                       
                            filterAbstractReviewers.AddCondition("av_submissionid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("avtex_whitepaper").Id);
                            filterAbstractReviewers.AddCondition("statecode", ConditionOperator.Equal, 0);
                            filterAbstractReviewers.AddCondition("av_assignedtouserid", ConditionOperator.NotNull); // 9458
                            List<Entity> abstractReviewerList = FetchMultipleRecords("av_workflowstepassignment", filterAbstractReviewers, new ColumnSet(new string[] { "av_assignedtouserid" }), service);
                            foreach(var singleAbstractReviewer in abstractReviewerList)
                            {
                                RetrievePrincipalAccessRequest submissionPrincipals = new RetrievePrincipalAccessRequest();
                                submissionPrincipals.Principal = new EntityReference() { LogicalName = "systemuser", Id = singleAbstractReviewer.GetAttributeValue<EntityReference>("av_assignedtouserid").Id };
                                submissionPrincipals.Target = new EntityReference() { LogicalName = "av_submission", Id = entity.GetAttributeValue<EntityReference>("avtex_whitepaper").Id };
                                RetrievePrincipalAccessResponse submissionPrincipalsResponse = (RetrievePrincipalAccessResponse)service.Execute(submissionPrincipals);
                                AccessRights individualRights = submissionPrincipalsResponse.AccessRights;
                                if (individualRights != AccessRights.None)
                                {
                                    PrincipalAccess fullProposalReviewerAccess = new PrincipalAccess();
                                    fullProposalReviewerAccess.Principal = new EntityReference() { LogicalName = "systemuser", Id = singleAbstractReviewer.GetAttributeValue<EntityReference>("av_assignedtouserid").Id };
                                    fullProposalReviewerAccess.AccessMask = individualRights;
                                    GrantAccessRequest accessRequest = new GrantAccessRequest();
                                    accessRequest.PrincipalAccess = fullProposalReviewerAccess;
                                    accessRequest.Target = new EntityReference() { LogicalName = "av_submission", Id = context.PrimaryEntityId };
                                    service.Execute(accessRequest);
                                    tracer.Trace("Rights copied for {0}: {1}", singleAbstractReviewer.GetAttributeValue<EntityReference>("av_assignedtouserid").Id, individualRights.ToString());
                                }

                            }
                        }
                        // end 9154
                    }
                    // Contact lookups
                    if (createCOIandSubmissionAssignment)
                    {
                        if (context.SharedVariables.ContainsKey("InheritedContractBranchChief"))
                        {
                            tracer.Trace("Creating CBO COI on CREATE");
                            // 1624
                            if (!CheckIfExcluded((EntityReference)context.SharedVariables["InheritedContractBranchChief"], entity, tracer, service))
                            {
                                tracer.Trace("Contracting Branch Chief not excluded - post create");
                                CreateCOI((EntityReference)context.SharedVariables["InheritedContractBranchChief"], tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                            }
                            CreateSubmissionAssignment((EntityReference)context.SharedVariables["InheritedContractBranchChief"], tracer, service, "Contracting Branch Chief", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        }

                        if (context.SharedVariables.ContainsKey("InheritedProgramBranchChief"))
                        {
                            tracer.Trace("Creating PBO COI on CREATE");
                            CreateCOI((EntityReference)context.SharedVariables["InheritedProgramBranchChief"], tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                            CreateSubmissionAssignment((EntityReference)context.SharedVariables["InheritedProgramBranchChief"], tracer, service, "Program Branch Chief/Designee", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        }
                        // 6372
                        if (context.SharedVariables.ContainsKey("InheritedProgramBranchChiefBackup"))
                        {
                            tracer.Trace("Creating PBO Backup COI on CREATE");
                            CreateCOI((EntityReference)context.SharedVariables["InheritedProgramBranchChiefBackup"], tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                            CreateSubmissionAssignment((EntityReference)context.SharedVariables["InheritedProgramBranchChiefBackup"], tracer, service, "Program Branch Chief/Designee", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        }
                        // END 6372

                        // 874
                        // A.L. 10/31/22 The following if may never run on creation (5261)
                        //if (entity.Contains("avtex_costreviewer"))
                        //{
                        //    tracer.Trace("Creating Cost Reviewer on CREATE");
                        //    // 1624
                        //    if (!CheckIfExcluded(entity.GetAttributeValue<EntityReference>("avtex_costreviewer"), entity, tracer, service))
                        //    {
                        //        tracer.Trace("avtex_costreviewer not excluded - post create");
                        //        CreateCOI(entity.GetAttributeValue<EntityReference>("avtex_costreviewer"), tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        //    }
                        //    CreateSubmissionAssignment(entity.GetAttributeValue<EntityReference>("avtex_costreviewer"), tracer, service, "Cost Reviewer", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        //}
                        // 882 - 886
                        if (context.SharedVariables.ContainsKey("InheritedSSA"))
                        {
                            tracer.Trace("Creating SSA on CREATE");
                            CreateCOI((EntityReference)context.SharedVariables["InheritedSSA"], tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                            CreateSubmissionAssignment((EntityReference)context.SharedVariables["InheritedSSA"], tracer, service, "SSA", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        }
                        if (context.SharedVariables.ContainsKey("InheritedSSEB"))
                        {
                            tracer.Trace("Creating SSEB on CREATE");
                            CreateCOI((EntityReference)context.SharedVariables["InheritedSSEB"], tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                            CreateSubmissionAssignment((EntityReference)context.SharedVariables["InheritedSSEB"], tracer, service, "SSEB", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        }
                        // 3627
                        if (context.SharedVariables.ContainsKey("InheritedProgramOfficer"))
                        {
                            tracer.Trace("Creating Program Officer on CREATE");
                            CreateCOI((EntityReference)context.SharedVariables["InheritedProgramOfficer"], tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                            CreateSubmissionAssignment((EntityReference)context.SharedVariables["InheritedProgramOfficer"], tracer, service, "Program Officer", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        }
                        // end 3627
                        // 6371
                        if (context.SharedVariables.ContainsKey("InheritedProgramOfficerBackup"))
                        {
                            tracer.Trace("Creating Program Officer Backup on CREATE");
                            CreateCOI((EntityReference)context.SharedVariables["InheritedProgramOfficerBackup"], tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                            CreateSubmissionAssignment((EntityReference)context.SharedVariables["InheritedProgramOfficerBackup"], tracer, service, "Program Officer", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        }
                        // end 6371
                        // 9453
                        if (context.SharedVariables.ContainsKey("InheritedSSABackup"))
                        {
                            tracer.Trace("Creating SSA Backup on CREATE");
                            CreateCOI((EntityReference)context.SharedVariables["InheritedSSABackup"], tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                            CreateSubmissionAssignment((EntityReference)context.SharedVariables["InheritedSSABackup"], tracer, service, "SSA", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        }
                        // end 9453

                    }
                    // 787 - Create private documents
                    // 
                    var submissionName = string.IsNullOrEmpty(entity.GetAttributeValue<string>("av_name")) ? "" : entity.GetAttributeValue<string>("av_name");
                    if (submissionTypeName != "BAA (White Paper)" && submissionTypeName != "BAA (Market Research Abstract)" && submissionTypeName.IndexOf("EZ BAA") == -1
                        && submissionTypeName != "RFI" && submissionTypeName != "RFP" && submissionTypeName != "RTOR")//5944 && 10259 IndexOf && 10659 (10641)
                    {
                        Entity newCostProposal = new Entity("avtex_costproposal");
                        newCostProposal["avtex_submissionid"] = new EntityReference() { Id = context.PrimaryEntityId, LogicalName = context.PrimaryEntityName };

                        newCostProposal["avtex_name"] = string.Format("Cost Proposal - {0}", submissionName);
                        service.Create(newCostProposal);
                        tracer.Trace("Created cost proposal");
                        //
                        if (!context.SharedVariables.ContainsKey("RFI_RFP_RTOR_Name"))
                        {
                            // 10641 No IGCE for R submission types
                            Entity newIGCE = new Entity("avtex_igcedocument");
                            newIGCE["avtex_submissionid"] = new EntityReference() { Id = context.PrimaryEntityId, LogicalName = context.PrimaryEntityName };
                            newIGCE["avtex_name"] = string.Format("IGCE Document - {0}", submissionName);
                            service.Create(newIGCE);
                            tracer.Trace("Created IGCE document");
                        }
                    }
                    //
                    if (submissionTypeName.IndexOf("EZ BAA") == -1 && submissionTypeName != "RFI" && submissionTypeName != "RFP" && submissionTypeName != "RTOR") // 10259 and RF/RT changes
                    {
                        Entity newtechnicalProposal = new Entity("avtex_technicaldocument");
                        newtechnicalProposal["avtex_submissionid"] = new EntityReference() { Id = context.PrimaryEntityId, LogicalName = context.PrimaryEntityName };
                        newtechnicalProposal["avtex_name"] = string.Format("Technical Proposal - {0}", submissionName);
                        service.Create(newtechnicalProposal);
                        tracer.Trace("Created tech proposal");
                    }
                    // 2235 - Make sure to create sequence ONLY if new submission is not cloned
                    // Call workflow
                    if ((!entity.Contains("avtex_whitepaper") || entity["avtex_whitepaper"] == null))// && !context.SharedVariables.ContainsKey("RFI_RFP_RTOR_Name")
                    {
                        tracer.Trace("Start sequence creation");
                        FilterExpression filterWorkflow = new FilterExpression();
                        filterWorkflow.AddCondition("name", ConditionOperator.Equal, "Submission: Assign sequence number (Existing Data)");
                        filterWorkflow.AddCondition("type", ConditionOperator.Equal, 1);
                        var workflowId = FetchMultipleRecords("workflow", filterWorkflow, new ColumnSet(false), service).FirstOrDefault();
                        if (workflowId != null)
                        {
                            tracer.Trace("About to launch: Submission: Assign sequence number (Existing Data)");
                            LaunchWorkflow(workflowId.Id.ToString(), context.PrimaryEntityId.ToString(), service);
                            tracer.Trace("Sequence workflow launched");
                        }
                    }
                    // end 2235
                    // 10659
                    if (context.SharedVariables.ContainsKey("RFI_RFP_RTOR_Name"))
                    {
                        //InheritedProgramPOC
                        if (context.SharedVariables.ContainsKey("InheritedProgramPOC"))
                        {
                            tracer.Trace("Creating ProgramPOC");
                            if ((string)context.SharedVariables["RFI_RFP_RTOR_Name"] != "RFI")
                            {
                                CreateCOI((EntityReference)context.SharedVariables["InheritedProgramPOC"], tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                            }
                            else
                            {
                                ShareSubmission((EntityReference)context.SharedVariables["InheritedProgramPOC"], new EntityReference() {LogicalName=context.PrimaryEntityName, Id=context.PrimaryEntityId }, service);
                            }
                            CreateSubmissionAssignment((EntityReference)context.SharedVariables["InheritedProgramPOC"], tracer, service, "Program POC", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        }
                        //InheritedProgramPOCBackup
                        if (context.SharedVariables.ContainsKey("InheritedProgramPOCBackup"))
                        {
                            tracer.Trace("Creating ProgramPOCBackup");
                            if ((string)context.SharedVariables["RFI_RFP_RTOR_Name"] != "RFI")
                            {
                                CreateCOI((EntityReference)context.SharedVariables["InheritedProgramPOCBackup"], tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                            }
                            else
                            {
                                ShareSubmission((EntityReference)context.SharedVariables["InheritedProgramPOCBackup"], new EntityReference() { LogicalName = context.PrimaryEntityName, Id = context.PrimaryEntityId }, service);
                            }

                            CreateSubmissionAssignment((EntityReference)context.SharedVariables["InheritedProgramPOCBackup"], tracer, service, "Program POC", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        }
                        //InheritedContractingSpecialist
                        if (context.SharedVariables.ContainsKey("InheritedContractingSpecialist"))
                        {
                            tracer.Trace("Creating ContractingSpecialist");
                            if ((string)context.SharedVariables["RFI_RFP_RTOR_Name"] != "RFI")
                            {
                                CreateCOI((EntityReference)context.SharedVariables["InheritedContractingSpecialist"], tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                            }
                            else
                            {
                                ShareSubmission((EntityReference)context.SharedVariables["InheritedContractingSpecialist"], new EntityReference() { LogicalName = context.PrimaryEntityName, Id = context.PrimaryEntityId }, service);
                            }
                            CreateSubmissionAssignment((EntityReference)context.SharedVariables["InheritedContractingSpecialist"], tracer, service, "Contract Specialist", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        }
                        //InheritedContractingSpecialistBackup
                        if (context.SharedVariables.ContainsKey("InheritedContractingSpecialistBackup"))
                        {
                            tracer.Trace("Creating ContractingSpecialist Backup");
                            if ((string)context.SharedVariables["RFI_RFP_RTOR_Name"] != "RFI")
                            {
                                CreateCOI((EntityReference)context.SharedVariables["InheritedContractingSpecialistBackup"], tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                            }
                            else
                            {
                                ShareSubmission((EntityReference)context.SharedVariables["InheritedContractingSpecialistBackup"], new EntityReference() { LogicalName = context.PrimaryEntityName, Id = context.PrimaryEntityId }, service);
                            }
                            CreateSubmissionAssignment((EntityReference)context.SharedVariables["InheritedContractingSpecialistBackup"], tracer, service, "Contract Specialist", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        }
                        //InheritedContractingOfficer
                        if (context.SharedVariables.ContainsKey("InheritedContractingOfficer"))
                        {
                            tracer.Trace("Creating Contracting Officer");
                            if ((string)context.SharedVariables["RFI_RFP_RTOR_Name"] != "RFI")
                            {
                                CreateCOI((EntityReference)context.SharedVariables["InheritedContractingOfficer"], tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                            }
                            else
                            {
                                ShareSubmission((EntityReference)context.SharedVariables["InheritedContractingOfficer"], new EntityReference() { LogicalName = context.PrimaryEntityName, Id = context.PrimaryEntityId }, service);
                            }
                            CreateSubmissionAssignment((EntityReference)context.SharedVariables["InheritedContractingOfficer"], tracer, service, "Contracting Officer", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        }
                        //InheritedContractingOfficerBackup
                        if (context.SharedVariables.ContainsKey("InheritedContractingOfficerBackup"))
                        {
                            tracer.Trace("Creating Contracting Officer Backup");
                            if ((string)context.SharedVariables["RFI_RFP_RTOR_Name"] != "RFI")
                            {
                                CreateCOI((EntityReference)context.SharedVariables["InheritedContractingOfficerBackup"], tracer, service, context.MessageName, context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                            }
                            else
                            {
                                ShareSubmission((EntityReference)context.SharedVariables["InheritedContractingOfficerBackup"], new EntityReference() { LogicalName = context.PrimaryEntityName, Id = context.PrimaryEntityId }, service);
                            }
                            CreateSubmissionAssignment((EntityReference)context.SharedVariables["InheritedContractingOfficerBackup"], tracer, service, "Contracting Officer", context.PrimaryEntityId, entity.GetAttributeValue<string>("av_name"));
                        }
                    }
                    // end 10659
                }

                if (context.Stage == (int)PluginStages.PreOperation && context.MessageName == "Update")
                {
                    tracer.Trace("PRE UPDATE");
                    // 2235
                    if (entity.Contains("avtex_submissionsequenceid") && entity["avtex_submissionsequenceid"] != null)
                    {
                        string submissionId = "";
                        preimage = (from x in context.PreEntityImages
                                    select x.Value).FirstOrDefault();
                        // create compound ID
                        // 10659 
                        string solicitationTypeLabel = "";
                        string aoiNumber = "";
                        if (preimage.Contains("avtex_solicitationtype") && preimage["avtex_solicitationtype"] != null)
                        {

                            solicitationTypeLabel = GetOptionSetValueLabel("av_submission", "avtex_solicitationtype", preimage.GetAttributeValue<OptionSetValue>("avtex_solicitationtype").Value, service).Replace("-", "");
                            var aoiRecord = service.Retrieve(preimage.GetAttributeValue<EntityReference>("avtex_areaofinterest").LogicalName, preimage.GetAttributeValue<EntityReference>("avtex_areaofinterest").Id, new ColumnSet(new string[] { "avtex_number" }));

                            if (aoiRecord.Contains("avtex_number"))
                            {
                                aoiNumber = aoiRecord.GetAttributeValue<string>("avtex_number");
                            }
                        }
                        else
                        {
                            // RFI/RFP/RTOR - 10659
                            if (preimage.Contains("avtex_federalopportunityid") && preimage["avtex_federalopportunityid"] != null)
                            {
                                tracer.Trace("Started sequencing RFI/RFP/RTOR");
                                Entity federalOpportunityRecord = service.Retrieve("avtex_federalopportunity", preimage.GetAttributeValue<EntityReference>("avtex_federalopportunityid").Id,
                                    new ColumnSet(new string[] { "avtex_opportunitytypeid", "avtex_requestnumber" }));
                                if (federalOpportunityRecord.Contains("avtex_opportunitytypeid") && federalOpportunityRecord["avtex_opportunitytypeid"] != null)
                                {
                                    Entity opportunityTypeRecord = service.Retrieve("avtex_opportunitytype", federalOpportunityRecord.GetAttributeValue<EntityReference>("avtex_opportunitytypeid").Id, new ColumnSet(new string[] { "avtex_opportunitytype" }));
                                    if (opportunityTypeRecord.Contains("avtex_opportunitytype") && opportunityTypeRecord["avtex_opportunitytype"] != null)
                                    {
                                        FilterExpression filterFedSubmissionType = new FilterExpression();
                                        filterFedSubmissionType.AddCondition("statecode", ConditionOperator.Equal, 0);// active
                                        filterFedSubmissionType.AddCondition("av_name", ConditionOperator.Equal, opportunityTypeRecord.GetAttributeValue<string>("avtex_opportunitytype"));
                                        var fedSubmissionTypeRecord = FetchMultipleRecords("av_submissiontype", filterFedSubmissionType, new ColumnSet(new string[] { "av_submissiontypeid", "av_name" }), service).FirstOrDefault();
                                        if (fedSubmissionTypeRecord != null)
                                        {
                                            solicitationTypeLabel = fedSubmissionTypeRecord.GetAttributeValue<string>("av_name");
                                            aoiNumber = federalOpportunityRecord.GetAttributeValue<string>("avtex_requestnumber");
                                            tracer.Trace($"Values found: {solicitationTypeLabel},{aoiNumber}");
                                        }
                                    }
                                }
                            }
                        }
                        string submissionYear = preimage.GetAttributeValue<DateTime>("avtex_submittedon").Year.ToString();
                        var sequenceRecord = service.Retrieve(entity.GetAttributeValue<EntityReference>("avtex_submissionsequenceid").LogicalName, entity.GetAttributeValue<EntityReference>("avtex_submissionsequenceid").Id, new ColumnSet(new string[] { "avtex_sequence" }));
                        string sequenceNumber = "";
                        if (sequenceRecord.Contains("avtex_sequence"))
                        {
                            sequenceNumber = sequenceRecord.GetAttributeValue<string>("avtex_sequence");
                        }
                        submissionId = string.Format("BDR-{0}-{1}-{2}-{3}", solicitationTypeLabel, aoiNumber, submissionYear, sequenceNumber);
                        // Verify if a suffix (F) is needed
                        if (preimage.Contains("avtex_whitepaper") && preimage["avtex_whitepaper"] != null)
                        {
                            submissionId = string.Format("{0}-F", submissionId);
                        }
                        //
                        entity["avtex_submissionid"] = submissionId;
                    }
                }

                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Update"))
                {
                    preimage = (from x in context.PreEntityImages
                                select x.Value).FirstOrDefault();
                    var submissionFlag = false;
                    var submissionName = "";
                    if (entity.Contains("av_name") && entity["av_name"] != null)
                    {
                        submissionName = entity.GetAttributeValue<string>("av_name");
                    }
                    else
                    {
                        submissionName = preimage.GetAttributeValue<string>("av_name");
                    }

                    if (entity.Contains("av_doyouwanttosubmitforfinalreview"))
                    {
                        //submissionFlag = entity.GetAttributeValue<bool>("av_doyouwanttosubmitforfinalreview");
                        // Assumption: When this flag is changed, it happens when changed to YES. So ignore thatfirst time.
                        submissionFlag = false;
                        // need to activate the first workflow step
                        if (entity.GetAttributeValue<bool>("av_doyouwanttosubmitforfinalreview"))
                        {
                            FilterExpression filterFirstWorkflowStep = new FilterExpression();
                            filterFirstWorkflowStep.AddCondition("av_submissionid", ConditionOperator.Equal, context.PrimaryEntityId);
                            filterFirstWorkflowStep.AddCondition("statecode", ConditionOperator.Equal, 0);
                            var firstWorkflowStep = FetchMultipleRecords("av_workflowstep", filterFirstWorkflowStep, new ColumnSet(false), "av_displayorder", OrderType.Ascending, service).FirstOrDefault();
                            if (firstWorkflowStep != null)
                            {
                                Entity changedFirstWorkflowStep = new Entity("av_workflowstep");
                                changedFirstWorkflowStep.Id = firstWorkflowStep.Id;
                                changedFirstWorkflowStep["av_datestarted"] = DateTime.UtcNow;
                                changedFirstWorkflowStep["av_currentlyactive"] = true;
                                service.Update(changedFirstWorkflowStep);
                            }
                        }

                    }
                    else
                    {
                        submissionFlag = preimage.GetAttributeValue<bool>("av_doyouwanttosubmitforfinalreview");
                    }
                    // Also need to excempt av_currentdeadline
                    if (entity.Contains("av_currentstepdeadline"))
                    {
                        submissionFlag = false;
                    }
                    var doValidate = true;

                    if (!submissionFlag)
                    {
                        doValidate = false;
                    }
                    // US 1624
                    if (CheckIfExcluded(new EntityReference() { LogicalName = "systemuser", Id = context.InitiatingUserId }, preimage, tracer, service))
                    {
                        doValidate = false;
                    }

                    // Check if user does have a COI or needs to create one
                    if (doValidate)
                    {
                        FilterExpression filterCOI = new FilterExpression();
                        filterCOI.AddCondition("statecode", ConditionOperator.Equal, 0);
                        filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, context.PrimaryEntityId);
                        filterCOI.AddCondition("av_userid", ConditionOperator.Equal, context.InitiatingUserId);
                        var associatedCOI = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(new string[] { "av_status" }), service).FirstOrDefault();
                        if (associatedCOI == null)
                        {
                            throw new InvalidPluginExecutionException("Cannot update submission until a COI Assessment record is created for current user.");
                        }
                        else
                        {
                            if (associatedCOI.Contains("av_status"))
                            {
                                var coiStatus = GetOptionSetValueLabel("av_coiassessment", "av_status", associatedCOI.GetAttributeValue<OptionSetValue>("av_status").Value, service);
                                if (coiStatus != "No COI")
                                {
                                    throw new InvalidPluginExecutionException("Cannot update submission until current user confirms 'No COI'.");
                                }
                            }
                            else
                            {
                                throw new InvalidPluginExecutionException("Cannot update submission until current user confirms 'No COI'.");
                            }
                        }
                    }
                    // A.L. 10/31/22 The following IF will never run
                    //if (context.Depth == 1)
                    //{
                    //    // Associated Users

                    //    if (entity.Contains("avtex_contractingbranchchiefuserid"))
                    //    {
                    //        tracer.Trace("Creating CBO COI on UPDATE");
                    //        // 1624
                    //        if (!CheckIfExcluded(entity.GetAttributeValue<EntityReference>("avtex_contractingbranchchiefuserid"), entity, tracer, service))
                    //        {
                    //            tracer.Trace("avtex_contractingbranchchiefuserid not excluded - post update - depth 1");
                    //            CreateCOI(entity.GetAttributeValue<EntityReference>("avtex_contractingbranchchiefuserid"), tracer, service, context.MessageName, context.PrimaryEntityId, submissionName);
                    //        }
                    //        CreateSubmissionAssignment(entity.GetAttributeValue<EntityReference>("avtex_contractingbranchchiefuserid"), tracer, service, "Contracting Branch Chief", context.PrimaryEntityId, submissionName);
                    //    }

                    //    if (entity.Contains("avtex_programbranchchiefuserid"))
                    //    {
                    //        tracer.Trace("Creating PBO COI on UPDATE");
                    //        CreateCOI(entity.GetAttributeValue<EntityReference>("avtex_programbranchchiefuserid"), tracer, service, context.MessageName, context.PrimaryEntityId, submissionName);
                    //        CreateSubmissionAssignment(entity.GetAttributeValue<EntityReference>("avtex_programbranchchiefuserid"), tracer, service, "Program Branch Chief/Designee", context.PrimaryEntityId, submissionName);
                    //    }
                    //    // 886
                    //    if (entity.Contains("avtex_sseb"))
                    //    {
                    //        tracer.Trace("Creating SSEB on UPDATE");
                    //        CreateCOI(entity.GetAttributeValue<EntityReference>("avtex_sseb"), tracer, service, context.MessageName, context.PrimaryEntityId, submissionName);
                    //        CreateSubmissionAssignment(entity.GetAttributeValue<EntityReference>("avtex_sseb"), tracer, service, "SSEB", context.PrimaryEntityId, submissionName);
                    //    }

                    //    // Only execute these if originates in the submission
                    //    // 874
                    //    if (entity.Contains("avtex_costreviewer"))
                    //    {
                    //        tracer.Trace("Creating Cost Reviewer on UPDATE");
                    //        // 1624
                    //        if (!CheckIfExcluded(entity.GetAttributeValue<EntityReference>("avtex_costreviewer"), entity, tracer, service))
                    //        {
                    //            tracer.Trace("avtex_costreviewer not excluded - post update - depth 1");
                    //            CreateCOI(entity.GetAttributeValue<EntityReference>("avtex_costreviewer"), tracer, service, context.MessageName, context.PrimaryEntityId, submissionName);
                    //        }
                    //        CreateSubmissionAssignment(entity.GetAttributeValue<EntityReference>("avtex_costreviewer"), tracer, service, "Cost Reviewer", context.PrimaryEntityId, submissionName);
                    //    }
                    //    // 882 - 886
                    //    if (entity.Contains("avtex_ssa"))
                    //    {
                    //        tracer.Trace("Creating SSA on UPDATE");
                    //        CreateCOI(entity.GetAttributeValue<EntityReference>("avtex_ssa"), tracer, service, context.MessageName, context.PrimaryEntityId, submissionName);
                    //        CreateSubmissionAssignment(entity.GetAttributeValue<EntityReference>("avtex_ssa"), tracer, service, "SSA", context.PrimaryEntityId, submissionName);
                    //    }
                    //    // 3627 - 
                    //    if (entity.Contains("avtex_programofficerid"))
                    //    {
                    //        tracer.Trace("Creating Program Officer on UPDATE");
                    //        CreateCOI(entity.GetAttributeValue<EntityReference>("avtex_programofficerid"), tracer, service, context.MessageName, context.PrimaryEntityId, submissionName);
                    //        CreateSubmissionAssignment(entity.GetAttributeValue<EntityReference>("avtex_programofficerid"), tracer, service, "Program Officer", context.PrimaryEntityId, submissionName);
                    //    }
                    //    // end 3627
                    //}

                }
                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "SetState" || context.MessageName == "SetStateDynamicEntity"))
                {
                    if (context.PreEntityImages.Contains("preimage") && context.PreEntityImages["preimage"] is Entity)
                    {
                        preimage = (Entity)context.PreEntityImages["preimage"];
                        tracer.Trace("Preimage initialized");
                    }
                    // 991
                    tracer.Trace("Validate before deactivate");
                    // US 5261 10/31/22
                    // Get Contracting Office assignment type
                    FilterExpression filterCOfficer = new FilterExpression();
                    filterCOfficer.AddCondition("statecode", ConditionOperator.Equal, 0);
                    filterCOfficer.AddCondition("av_name", ConditionOperator.Equal, "Contracting Officer");
                    var contractingOfficerType = FetchMultipleRecords("av_assignmenttype", filterCOfficer, new ColumnSet(false), service).FirstOrDefault();
                    if (contractingOfficerType != null)
                    {
                        // Verify that calling user is a Contracting Officer
                        FilterExpression filterVerifyCOfficer = new FilterExpression();
                        filterVerifyCOfficer.AddCondition("av_assignmenttypeid", ConditionOperator.Equal, contractingOfficerType.Id);
                        filterVerifyCOfficer.AddCondition("av_assignedtouserid", ConditionOperator.Equal, context.InitiatingUserId);
                        filterVerifyCOfficer.AddCondition("av_submissionid", ConditionOperator.Equal, context.PrimaryEntityId);
                        var userAsContractingOfficer = FetchMultipleRecords("av_workflowstepassignment", filterVerifyCOfficer, new ColumnSet(false), service).FirstOrDefault();
                        if (userAsContractingOfficer != null)
                        {
                            if ((preimage.Contains("avtex_overridedeactivation") && !preimage.GetAttributeValue<bool>("avtex_overridedeactivation")) || !preimage.Contains("avtex_overridedeactivation"))
                            {
                                var statusReason = (OptionSetValue)context.InputParameters["Status"];
                                var statusReasonLabel = GetOptionSetValueLabel("av_submission", "statuscode", statusReason.Value, service);
                                if (statusReasonLabel.ToLower() == "active")
                                {
                                    // don't validate on reactivatiion
                                    return;
                                }
                                if (statusReasonLabel.ToLower() != "withdrawn")
                                {
                                    tracer.Trace("Not allowed statusreason");
                                    throw new InvalidPluginExecutionException("Only 'Withdrawn' is available as a deactivation reason.");
                                }
                                tracer.Trace("OK to withdraw");
                            }
                        }
                        else
                        {
                            tracer.Trace("Not the contracting officer");
                            throw new InvalidPluginExecutionException("Only the Contracting Officer can withdraw a submission.");
                        }
                        //

                    }
                    // end 991
                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        private bool CheckIfExcluded(EntityReference entityReference, Entity entity, ITracingService tracer, IOrganizationService service)
        {
            // 1624
            bool isExcluded = false;
            List<Guid> shouldExclude = new List<Guid>();
            List<Guid> shouldInclude = new List<Guid>();

            FilterExpression filterExcluded = new FilterExpression();
            filterExcluded.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterExcluded.AddCondition("av_name", ConditionOperator.In, new string[] {"Contracting Branch Chief", "Contracting Officer",
                "Cost Reviewer"});
            var excludedRoles = FetchMultipleRecords("av_assignmenttype", filterExcluded, new ColumnSet(false), service);
            // List of INCLUDED
            FilterExpression filterIncluded = new FilterExpression();
            filterIncluded.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterIncluded.AddCondition("av_name", ConditionOperator.In, new string[] {"Program Branch Chief/Designee",
                "TEP Chair", "SSEB", "SSA"});
            var includedRoles = FetchMultipleRecords("av_assignmenttype", filterIncluded, new ColumnSet(false), service);
            // Fetch all SubmissionAssignment for current Submission
            FilterExpression filterAssignments = new FilterExpression();
            filterAssignments.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterAssignments.AddCondition("av_submissionid", ConditionOperator.Equal, entity.Id);
            var associatedAssignments = FetchMultipleRecords("av_workflowstepassignment", filterAssignments,
                new ColumnSet(new string[] { "av_assignmenttypeid", "av_assignedtouserid" }), service);
            foreach (var singleAssignment in associatedAssignments)
            {
                if (excludedRoles.Where(x => x.Id == singleAssignment.GetAttributeValue<EntityReference>("av_assignmenttypeid").Id).Count() > 0)
                {
                    shouldExclude.Add(singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid").Id);
                }
                if (includedRoles.Where(x => x.Id == singleAssignment.GetAttributeValue<EntityReference>("av_assignmenttypeid").Id).Count() > 0)
                {
                    shouldInclude.Add(singleAssignment.GetAttributeValue<EntityReference>("av_assignedtouserid").Id);
                }
            }

            IEnumerable<Guid> belongsToExcluded = from x in shouldExclude
                                                  where x.Equals(entityReference.Id)
                                                  select x;
            if (belongsToExcluded.Count() > 0)
            {
                isExcluded = true;
                tracer.Trace("Should be excluded");
            }
            IEnumerable<Guid> belongsToIncluded = from x in shouldInclude
                                                  where x.Equals(entityReference.Id)
                                                  select x;
            if (belongsToIncluded.Count() > 0)
            {
                isExcluded = false;
                tracer.Trace("Should NOT be excluded");
            }

            return isExcluded;
        }

        private void CreateCOI(EntityReference userEntityReference, ITracingService tracer, IOrganizationService service, string operation, Guid submissionId, string submissionName)
        {
            tracer.Trace("COI on {0}", operation);
            if (userEntityReference != null)
            {
                var proceedToCreateCOI = true;
                // Check if COI hasn't been created
                //if (operation == "Update")
                //{
                FilterExpression filterCOI = new FilterExpression();
                filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, submissionId);
                filterCOI.AddCondition("av_userid", ConditionOperator.Equal, userEntityReference.Id);
                filterCOI.AddCondition("statecode", ConditionOperator.Equal, 0);
                var relatedCOI = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(false), service);
                if (relatedCOI.Count() != 0)
                {
                    proceedToCreateCOI = false;
                }
                //}
                //
                if (proceedToCreateCOI)
                {
                    Entity newCOI = new Entity("av_coiassessment");
                    newCOI["av_submissionid"] = new EntityReference() { LogicalName = "av_submission", Id = submissionId };
                    newCOI["av_userid"] = new EntityReference() { LogicalName = "systemuser", Id = userEntityReference.Id };
                    var userName = service.Retrieve("systemuser", userEntityReference.Id, new ColumnSet(new string[] { "fullname" })).GetAttributeValue<string>("fullname");
                    var coiDescription = userName;
                    newCOI["av_name"] = coiDescription;
                    // 5241
                    // Get read privileges for COI
                    FilterExpression filterCoiPrivilege = new FilterExpression();
                    filterCoiPrivilege.AddCondition("name", ConditionOperator.Equal, "prvReadav_coiassessment");
                    var readCOIPrivilege = FetchMultipleRecords("privilege", filterCoiPrivilege, new ColumnSet(false), service).FirstOrDefault();
                    // Get all roles that have this privilege (include lookup to role to grab name)
                    FilterExpression filterRolePrivileges = new FilterExpression();
                    filterRolePrivileges.AddCondition("privilegeid", ConditionOperator.Equal, readCOIPrivilege.Id);
                    QueryExpression queryRolePrivileges = new QueryExpression("roleprivileges");
                    queryRolePrivileges.NoLock = true;
                    queryRolePrivileges.ColumnSet = new ColumnSet(new string[] { "roleid" });
                    queryRolePrivileges.Criteria = filterRolePrivileges;
                    LinkEntity linkPriv_Roles = new LinkEntity("roleprivileges", "role", "roleid", "roleid", JoinOperator.Inner);
                    linkPriv_Roles.Columns = new ColumnSet(new string[] { "name" });
                    queryRolePrivileges.LinkEntities.Add(linkPriv_Roles);
                    var rolePrivilegesEntity = service.RetrieveMultiple(queryRolePrivileges);
                    // Get roles for current user (include lookup to role to grab name)
                    FilterExpression filterUserRoles = new FilterExpression();
                    filterUserRoles.AddCondition("systemuserid", ConditionOperator.Equal, userEntityReference.Id);
                    QueryExpression queryUserRoles = new QueryExpression("systemuserroles");
                    queryUserRoles.NoLock = true;
                    queryUserRoles.ColumnSet = new ColumnSet(new string[] { "roleid" });
                    queryUserRoles.Criteria = filterUserRoles;
                    LinkEntity linkUserRole_Role = new LinkEntity("systemuserroles", "role", "roleid", "roleid", JoinOperator.Inner);
                    linkUserRole_Role.Columns = new ColumnSet(new string[] { "name" });
                    queryUserRoles.LinkEntities.Add(linkUserRole_Role);
                    var userRolesEntity = service.RetrieveMultiple(queryUserRoles);
                    // FIND Matches
                    var rolePrivilegesList = rolePrivilegesEntity.Entities.Select(x => x.GetAttributeValue<String>("name"));
                    var userRolesList = userRolesEntity.Entities.Select(y => y.GetAttributeValue<String>("name"));
                    var intersectArrays = rolePrivilegesList.Intersect(userRolesList);
                    //
                    if (intersectArrays.Count() > 0)
                    {
                        tracer.Trace("At least 1 match found");
                        newCOI["ownerid"] = new EntityReference() { LogicalName = "systemuser", Id = userEntityReference.Id };
                    }
                    // END 5241
                    service.Create(newCOI);
                }
            }
        }

        private void CreateSubmissionAssignment(EntityReference userEntityReference, ITracingService tracer, IOrganizationService service, string assignmentType, Guid submissionId, string submissionName)
        {
            if (userEntityReference != null)
            {
                tracer.Trace("Started submission assignment");
                var proceed = true;
                FilterExpression filterAssignmentType = new FilterExpression();
                filterAssignmentType.AddCondition("statecode", ConditionOperator.Equal, 0);
                filterAssignmentType.AddCondition("av_name", ConditionOperator.Equal, assignmentType);
                var assignmentId = FetchMultipleRecords("av_assignmenttype", filterAssignmentType, new ColumnSet(false), service).FirstOrDefault();
                if (assignmentId != null)
                {
                    FilterExpression filterAssignment = new FilterExpression();
                    filterAssignment.AddCondition("av_submissionid", ConditionOperator.Equal, submissionId);
                    filterAssignment.AddCondition("av_assignedtouserid", ConditionOperator.Equal, userEntityReference.Id);
                    filterAssignment.AddCondition("av_assignmenttypeid", ConditionOperator.Equal, assignmentId.Id);
                    filterAssignment.AddCondition("statecode", ConditionOperator.Equal, 0);
                    var relatedAssignment = FetchMultipleRecords("av_workflowstepassignment", filterAssignment, new ColumnSet(false), service).FirstOrDefault();
                    if (relatedAssignment != null)
                    {
                        proceed = false;
                        tracer.Trace("Submission Assignmnent already there.");
                    }

                    //
                    if (proceed)
                    {
                        Entity newAssignment = new Entity("av_workflowstepassignment");
                        newAssignment["av_submissionid"] = new EntityReference() { LogicalName = "av_submission", Id = submissionId };
                        newAssignment["av_assignedtouserid"] = new EntityReference() { LogicalName = "systemuser", Id = userEntityReference.Id };
                        newAssignment["av_assignmenttypeid"] = new EntityReference() { LogicalName = "av_assignmenttype", Id = assignmentId.Id };
                        var userName = service.Retrieve("systemuser", userEntityReference.Id, new ColumnSet(new string[] { "fullname" })).GetAttributeValue<string>("fullname");
                        var assignmentDescription = string.Format("Submission '{1}' assigned to {0} on {2}", userName, submissionName, DateTime.Now.ToLongDateString());
                        newAssignment["av_name"] = assignmentDescription;
                        newAssignment["avtex_reviewername"] = userName;//8970
                        service.Create(newAssignment);
                    }
                }
                else
                {
                    throw new Exception(string.Format("Assignment type '{0}' does not exist. Please consult with your system administrator.", assignmentType));
                }
            }
        }
        //

        private void CloneWorkflowStepExtension(EntityReference stepReference, EntityReference newStepReference, IOrganizationService service, ITracingService tracer)
        {
            // Get associated workflows
            FilterExpression filterExtensionTemplate = new FilterExpression();
            filterExtensionTemplate.AddCondition("av_workflowtemplateid", ConditionOperator.Equal, stepReference.Id);
            filterExtensionTemplate.AddCondition("statecode", ConditionOperator.Equal, 0);
            var workflowList = FetchMultipleRecords("av_workflowstepextension", filterExtensionTemplate, new ColumnSet(new string[] { "av_name", "av_runonactivation", "av_runoncompletion", "av_workflowid" }), service);
            foreach (var singleWorkflow in workflowList)
            {
                // "av_workflowstepid" gets newStepReference
                Entity newWorkflowStepExtension = new Entity(singleWorkflow.LogicalName);
                List<FieldMap> fieldMapList = new List<FieldMap>();
                fieldMapList.Add(new FieldMap() { sourceField = "av_name", targetField = "av_name" });
                fieldMapList.Add(new FieldMap() { sourceField = "av_runonactivation", targetField = "av_runonactivation" });
                fieldMapList.Add(new FieldMap() { sourceField = "av_runoncompletion", targetField = "av_runoncompletion" });
                fieldMapList.Add(new FieldMap() { sourceField = "av_workflowid", targetField = "av_workflowid" });
                newWorkflowStepExtension = EntityMapper(newWorkflowStepExtension, singleWorkflow, fieldMapList, tracer);
                newWorkflowStepExtension.Attributes.Add("av_workflowstepid", new EntityReference() { Id = newStepReference.Id, LogicalName = newStepReference.LogicalName });
                CreateRequest createNewStepExtensionRequest = new CreateRequest();
                createNewStepExtensionRequest.Target = newWorkflowStepExtension;
                service.Execute(createNewStepExtensionRequest);
            }
        }

        private void CloneQuestion(EntityReference stepReference, EntityReference newStepReference, IOrganizationService service, ITracingService tracer, IPluginExecutionContext context)
        {
            // Get asssociated questions
            FilterExpression filterExtensionTemplate = new FilterExpression();
            filterExtensionTemplate.AddCondition("av_workflowtemplateid", ConditionOperator.Equal, stepReference.Id);
            filterExtensionTemplate.AddCondition("statecode", ConditionOperator.Equal, 0);
            var questionList = FetchMultipleRecords("av_questiontemplate", filterExtensionTemplate, new ColumnSet(new string[] { "av_summary", "av_body", "av_displayorder", "av_responsedatatype", "av_rangeminimum", "av_rangemaximum", "av_additionalinformation", "av_isrequired", "avtex_validfrom", "avtex_validuntil" }), service);
            questionList = FilterValidityRange(questionList, "avtex_validfrom", "avtex_validuntil", tracer);
            foreach (var singleQuestion in questionList)
            {
                Entity newQuestion = new Entity("av_question");
                List<FieldMap> fieldMapList = new List<FieldMap>();
                fieldMapList.Add(new FieldMap() { sourceField = "av_summary", targetField = "av_summary" });
                fieldMapList.Add(new FieldMap() { sourceField = "av_body", targetField = "av_body" });
                fieldMapList.Add(new FieldMap() { sourceField = "av_displayorder", targetField = "av_displayorder" });
                fieldMapList.Add(new FieldMap() { sourceField = "av_responsedatatype", targetField = "av_responsedatatype" });
                fieldMapList.Add(new FieldMap() { sourceField = "av_rangeminimum", targetField = "av_rangeminimum" });
                fieldMapList.Add(new FieldMap() { sourceField = "av_rangemaximum", targetField = "av_rangemaximum" });
                fieldMapList.Add(new FieldMap() { sourceField = "av_additionalinformation", targetField = "av_additionalinformation" });
                fieldMapList.Add(new FieldMap() { sourceField = "av_isrequired", targetField = "av_isrequired" });
                newQuestion = EntityMapper(newQuestion, singleQuestion, fieldMapList, tracer);
                newQuestion.Attributes.Add("av_workflowstepid", new EntityReference() { Id = newStepReference.Id, LogicalName = newStepReference.LogicalName });
                newQuestion.Attributes.Add("av_questiontemplateid", new EntityReference() { Id = singleQuestion.Id, LogicalName = singleQuestion.LogicalName });
                CreateRequest createNewQuestionRequest = new CreateRequest();
                createNewQuestionRequest.Target = newQuestion;
                service.Execute(createNewQuestionRequest);

            }
        }

        private void CloneWorkflowSteps(Entity entity, IOrganizationService service, ITracingService tracer, IPluginExecutionContext context)
        {
            try
            {
                // find all CollaborationTemplate records for casetype
                FilterExpression filterCollaborationTemplate = new FilterExpression();
                filterCollaborationTemplate.AddCondition("statecode", ConditionOperator.Equal, 0);
                filterCollaborationTemplate.AddCondition("av_submissiontypeid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("av_submissiontypeid").Id);
                // TODO: if validity ranges are used, we need to expand this filter
                var stepList = FetchMultipleRecords("av_workflowtemplate", filterCollaborationTemplate,
                    new ColumnSet(new string[] { "av_workflowid", "av_displayorder", "av_maximumduration", "av_name", "av_nextstep",
                        "av_nextsteponrejection", "av_previousstep", "av_processstageid", "ownerid", "av_validfrom", "av_validuntil",
                        "avtex_additionalinformation" }), service);
                stepList = stepList.OrderBy(x => x.GetAttributeValue<int>("av_displayorder")).ToList();
                int stepCounter = 0;
                // Create an ExecuteTransactionRequest object. 
                // REMOVED: Since we need Cascading/Hierarchical records cloned
                //var requestToCreateRecords = new ExecuteTransactionRequest()
                //{
                //    // Create an empty organization request collection.
                //    Requests = new OrganizationRequestCollection(),
                //    ReturnResponses = true
                //};
                // 10/8/19 Make submission's owner the same as of step 1 owner
                Entity updatedSubmission = new Entity(context.PrimaryEntityName);
                updatedSubmission.Id = context.PrimaryEntityId;
                var totalDuration = 0;
                stepList = FilterValidityRange(stepList, "av_validfrom", "av_validuntil", tracer);
                foreach (var singleStep in stepList)
                {
                    tracer.Trace("Checking validity of {0}", singleStep.GetAttributeValue<string>("av_name"));
                    stepCounter++;
                    totalDuration += singleStep.Contains("av_maximumduration") && singleStep["av_maximumduration"] != null ? singleStep.GetAttributeValue<int>("av_maximumduration") : 0;
                    tracer.Trace("TotalDuration: {0}", totalDuration);
                    List<FieldMap> fieldMapList = new List<FieldMap>();
                    fieldMapList.Add(new FieldMap() { sourceField = "av_workflowid", targetField = "av_workflowid" });
                    fieldMapList.Add(new FieldMap() { sourceField = "av_displayorder", targetField = "av_displayorder" });
                    fieldMapList.Add(new FieldMap() { sourceField = "av_maximumduration", targetField = "av_maximumduration" });
                    fieldMapList.Add(new FieldMap() { sourceField = "avtex_earlywarningtargetdays", targetField = "avtex_earlywarningtargetdays" });// US402
                    fieldMapList.Add(new FieldMap() { sourceField = "av_name", targetField = "av_name" });
                    fieldMapList.Add(new FieldMap() { sourceField = "av_nextstep", targetField = "av_nextstep" });
                    fieldMapList.Add(new FieldMap() { sourceField = "av_nextsteponrejection", targetField = "av_nextsteponrejection" });
                    fieldMapList.Add(new FieldMap() { sourceField = "av_previousstep", targetField = "av_previousstep" });
                    fieldMapList.Add(new FieldMap() { sourceField = "av_processstageid", targetField = "av_processstageid" });
                    fieldMapList.Add(new FieldMap() { sourceField = "ownerid", targetField = "ownerid" });
                    fieldMapList.Add(new FieldMap() { sourceField = "avtex_additionalinformation", targetField = "avtex_additionalinformation" });//3436
                    Entity newWorkflowStep = new Entity("av_workflowstep");
                    newWorkflowStep = EntityMapper(newWorkflowStep, singleStep, fieldMapList, tracer);
                    newWorkflowStep.Attributes.Add("av_submissionid", new EntityReference() { LogicalName = entity.LogicalName, Id = entity.Id });
                    newWorkflowStep.Attributes.Add("av_workflowtemplateid", new EntityReference() { LogicalName = "av_workflowtemplate", Id = singleStep.Id });
                    if (stepCounter == 1)
                    {
                        // 931
                        newWorkflowStep.Attributes.Add("av_datestarted", DateTime.UtcNow);
                        newWorkflowStep.Attributes.Add("av_currentlyactive", true);
                        // updatedSubmission.Attributes.Add("ownerid", new EntityReference() { LogicalName = newWorkflowStep.GetAttributeValue<EntityReference>("ownerid").LogicalName, Id = newWorkflowStep.GetAttributeValue<EntityReference>("ownerid").Id });
                    }
                    CreateRequest createNewStepRequest = new CreateRequest();
                    createNewStepRequest.Target = newWorkflowStep;

                    CreateResponse createNewStepResponse = (CreateResponse)service.Execute(createNewStepRequest);
                    // assuming that it succeeds
                    CloneWorkflowStepExtension(singleStep.ToEntityReference(), new EntityReference() { Id = createNewStepResponse.id, LogicalName = newWorkflowStep.LogicalName }, service, tracer);
                    CloneQuestion(singleStep.ToEntityReference(), new EntityReference() { Id = createNewStepResponse.id, LogicalName = newWorkflowStep.LogicalName }, service, tracer, context);
                    AssociateRoles(singleStep.Id, createNewStepResponse.id, service, tracer);
                }
                // 10/08/19
                updatedSubmission["avtex_overallduration"] = totalDuration;//US402
                service.Update(updatedSubmission);

            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }

        }

        private void AssociateRoles(Guid WorkflowTemplateId, Guid WorkflowStepId, IOrganizationService service, ITracingService tracer)
        {
            try
            {
                FilterExpression filterRoles = new FilterExpression();
                filterRoles.AddCondition("av_workflowtemplateid", ConditionOperator.Equal, WorkflowTemplateId);
                List<Entity> rolesList = FetchMultipleRecords("avtex_submissionassignmenttype_m2m_workflowte", filterRoles, new ColumnSet(new string[] { "av_assignmenttypeid" }), service);
                if (rolesList.Count > 0)
                {
                    EntityReferenceCollection relatedEntities = new EntityReferenceCollection();
                    foreach (var singleRole in rolesList)
                    {
                        relatedEntities.Add(new EntityReference() { LogicalName = "av_assignmenttype", Id = singleRole.GetAttributeValue<Guid>("av_assignmenttypeid") });
                    }
                    AssociateRequest associateRoleRequest = new AssociateRequest();
                    associateRoleRequest.RelatedEntities = relatedEntities;
                    associateRoleRequest.Target = new EntityReference() { LogicalName = "av_workflowstep", Id = WorkflowStepId };
                    associateRoleRequest.Relationship = new Relationship("avtex_SubmissionAssignmentType_M2M_WorkflowStep");
                    service.Execute(associateRoleRequest);
                }

            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        private List<Entity> FilterValidityRange(List<Entity> stepList, string validFrom, string validUntil, ITracingService tracer)
        {
            List<Entity> filteredList = new List<Entity>();
            foreach (var singleRecord in stepList)
            {
                bool passedValidityRage = false;
                if (!singleRecord.Contains(validFrom) && !singleRecord.Contains(validUntil))
                {
                    tracer.Trace("No validity range");
                    passedValidityRage = true;
                }
                else
                {
                    if (singleRecord.Contains(validFrom) && !singleRecord.Contains(validUntil)
                        && DateTime.Compare(singleRecord.GetAttributeValue<DateTime>(validFrom).ToUniversalTime(), DateTime.UtcNow) < 0)
                    {
                        tracer.Trace("Only From");
                        passedValidityRage = true;
                    }
                    else
                        if (!singleRecord.Contains(validFrom) && singleRecord.Contains(validUntil)
                        && DateTime.Compare(DateTime.UtcNow, singleRecord.GetAttributeValue<DateTime>(validUntil).ToUniversalTime()) < 0)
                    {
                        tracer.Trace("Only Until");
                        passedValidityRage = true;
                    }
                    else
                        if (singleRecord.Contains(validFrom) && singleRecord.Contains(validUntil)
                        && DateTime.Compare(singleRecord.GetAttributeValue<DateTime>(validFrom).ToUniversalTime(), singleRecord.GetAttributeValue<DateTime>(validUntil).ToUniversalTime()) < 0 && DateTime.Compare(DateTime.UtcNow, singleRecord.GetAttributeValue<DateTime>(validUntil).ToUniversalTime()) < 0)
                    {
                        tracer.Trace("Within Validity Range");
                        passedValidityRage = true;
                    }
                }
                if (passedValidityRage)
                {
                    tracer.Trace("Returning record");
                    filteredList.Add(singleRecord);
                }
            }

            return filteredList;
        }
        #region helpers

        public List<Entity> FetchMultipleRecords(string entityName, FilterExpression filter, ColumnSet columnset, IOrganizationService crmService)
        {
            List<Entity> fetchedRecords = new List<Entity>();
            if (!string.IsNullOrEmpty(entityName))
            {
                RetrieveMultipleRequest retrieveRequest = new RetrieveMultipleRequest();
                QueryExpression query = new QueryExpression();
                query.EntityName = entityName;
                query.ColumnSet = columnset;
                query.Criteria = filter;
                query.NoLock = true;
                retrieveRequest.Query = query;
                RetrieveMultipleResponse retrieveResponse = (RetrieveMultipleResponse)crmService.Execute(retrieveRequest);
                fetchedRecords = retrieveResponse.EntityCollection.Entities.ToList();
            }
            //
            return fetchedRecords;
        }

        public List<Entity> FetchMultipleRecords(string entityName, FilterExpression filter, ColumnSet columnset, string sort, OrderType sortType, IOrganizationService crmService)
        {
            List<Entity> fetchedRecords = new List<Entity>();

            if (!string.IsNullOrEmpty(entityName))
            {
                RetrieveMultipleRequest retrieveRequest = new RetrieveMultipleRequest();
                QueryExpression query = new QueryExpression();
                query.EntityName = entityName;
                query.ColumnSet = columnset;
                query.Criteria = filter;
                query.NoLock = true;
                query.AddOrder(sort, sortType);
                retrieveRequest.Query = query;
                RetrieveMultipleResponse retrieveResponse = (RetrieveMultipleResponse)crmService.Execute(retrieveRequest);
                fetchedRecords = retrieveResponse.EntityCollection.Entities.ToList();
            }
            return fetchedRecords;
        }

        private Entity EntityMapper(Entity targetEntity, Entity sourceEntity, List<FieldMap> fieldList, ITracingService tracer)
        {
            foreach (var fieldMap in fieldList)
            {
                if (sourceEntity.Contains(fieldMap.sourceField))
                {
                    //tracer.Trace("Mapping: {0} - {1}", fieldMap.sourceField, sourceEntity.Attributes[fieldMap.sourceField].GetType().Name);
                    // get the right type
                    switch (sourceEntity.Attributes[fieldMap.sourceField].GetType().Name)
                    {
                        case "String":
                            targetEntity.Attributes.Add(fieldMap.targetField, sourceEntity.Attributes[fieldMap.sourceField].ToString());
                            break;
                        case "OptionSetValue":
                            targetEntity.Attributes.Add(fieldMap.targetField, (OptionSetValue)sourceEntity.Attributes[fieldMap.sourceField]);
                            break;
                        case "Boolean":
                        case "bool":
                            targetEntity.Attributes.Add(fieldMap.targetField, (bool)sourceEntity.Attributes[fieldMap.sourceField]);
                            break;
                        case "EntityReference":
                            targetEntity.Attributes.Add(fieldMap.targetField, new EntityReference() { LogicalName = ((EntityReference)sourceEntity.Attributes[fieldMap.sourceField]).LogicalName, Id = ((EntityReference)sourceEntity.Attributes[fieldMap.sourceField]).Id });
                            //// DEBUGGING
                            //tracer.Trace("EntityReference mapping- Logical:{0} Id:{1}", ((EntityReference)sourceEntity.Attributes[fieldMap.sourceField]).LogicalName, ((EntityReference)sourceEntity.Attributes[fieldMap.sourceField]).Id);
                            //// END DEBUGGING
                            break;
                        case "DateTime":
                            targetEntity.Attributes.Add(fieldMap.targetField, (DateTime)sourceEntity.Attributes[fieldMap.sourceField]);
                            break;
                        case "Guid":
                            targetEntity.Attributes.Add(fieldMap.targetField, (Guid)sourceEntity.Attributes[fieldMap.sourceField]);
                            break;
                        case "Decimal":
                            targetEntity.Attributes.Add(fieldMap.targetField, (Decimal)sourceEntity.Attributes[fieldMap.sourceField]);
                            break;
                        default:
                            targetEntity.Attributes.Add(fieldMap.targetField, sourceEntity.Attributes[fieldMap.sourceField]);
                            break;
                    }
                }
            }

            return targetEntity;
        }

        public void LaunchWorkflow(string workflowId, string entityId, IOrganizationService crmService)
        {
            ExecuteWorkflowRequest workflowRequest = new ExecuteWorkflowRequest();
            workflowRequest.WorkflowId = new Guid(workflowId);
            workflowRequest.EntityId = new Guid(entityId);
            ExecuteWorkflowResponse workflowResponse = (ExecuteWorkflowResponse)crmService.Execute(workflowRequest);
        }

        public void ShareSubmission(EntityReference userReference, EntityReference submissionReference, IOrganizationService service)
        {
            PrincipalAccess userAccess = new PrincipalAccess();
            userAccess.Principal = userReference;
            userAccess.AccessMask = AccessRights.ReadAccess | AccessRights.WriteAccess;
            GrantAccessRequest accessRequest = new GrantAccessRequest();
            accessRequest.PrincipalAccess = userAccess;
            accessRequest.Target = submissionReference;
            service.Execute(accessRequest);
        }

        private List<DateTime> LoadHolidays(IOrganizationService crmService)
        {
            QueryExpression queryCalendar = new QueryExpression();
            queryCalendar.EntityName = "calendar";
            FilterExpression filterCalendar = new FilterExpression();
            filterCalendar.AddCondition("name", ConditionOperator.Equal, "Business Closure Calendar");
            queryCalendar.Criteria = filterCalendar;
            var fetchedHoliday = crmService.RetrieveMultiple(queryCalendar);
            List<DateTime> selectedHolidays = new List<DateTime>();
            if (fetchedHoliday != null)
            {
                EntityCollection holidayCollection = (EntityCollection)fetchedHoliday.Entities[0].Attributes["calendarrules"];
                foreach (Entity currentHoliday in holidayCollection.Entities)
                {
                    selectedHolidays.Add(currentHoliday.GetAttributeValue<DateTime>("effectiveintervalstart"));
                }
            }
            return selectedHolidays;
        }

        private bool IsHoliday(DateTime processedDate, List<DateTime> holidays)
        {
            bool isHoliday = false;
            //
            int holidayCount = (from d in holidays
                                where d.ToShortDateString() == processedDate.ToShortDateString()
                                select d).Count();
            if (holidayCount > 0)
            {
                isHoliday = true;
            }
            //
            return isHoliday;
        }

        private DateTime AddBusinessDays(DateTime startDate, int offset, IOrganizationService crmService)
        {
            List<DateTime> holidays = LoadHolidays(crmService);
            DateTime processedDate = startDate;
            if (offset != 0)
            {
                int days = offset;
                int direction = days < 0 ? -1 : 1;

                while (days != 0)
                {
                    processedDate = processedDate.AddDays(direction);
                    if (processedDate.DayOfWeek != DayOfWeek.Saturday && processedDate.DayOfWeek != DayOfWeek.Sunday && !IsHoliday(processedDate, holidays))
                    {
                        days -= direction;
                    }
                }
            }
            return processedDate;
        }

        public static string GetOptionSetValueLabel(string entityName, string attributeName, int optionsetvalue, IOrganizationService crmService)
        {
            string fetchedLabel = String.Empty;
            RetrieveAttributeRequest attributeRequest = new RetrieveAttributeRequest()
            {
                EntityLogicalName = entityName,
                LogicalName = attributeName,
                RetrieveAsIfPublished = false
            };
            RetrieveAttributeResponse response = (RetrieveAttributeResponse)crmService.Execute(attributeRequest);
            AttributeMetadata metadata = (AttributeMetadata)response.AttributeMetadata;
            string optionsetType = metadata.GetType().Name.ToLowerInvariant();
            Microsoft.Xrm.Sdk.Label metadataLabel = null;
            switch (optionsetType)
            {
                case "picklistattributemetadata":
                    PicklistAttributeMetadata picklistAttributes = (PicklistAttributeMetadata)metadata;
                    metadataLabel = (from l in picklistAttributes.OptionSet.Options
                                     where l.Value == optionsetvalue
                                     select l.Label).FirstOrDefault();
                    break;
                case "statusattributemetadata":
                    StatusAttributeMetadata statusAttributes = (StatusAttributeMetadata)metadata;
                    metadataLabel = (from l in statusAttributes.OptionSet.Options
                                     where l.Value == optionsetvalue
                                     select l.Label).FirstOrDefault();
                    break;
                case "stateattributemetadata":
                    StateAttributeMetadata stateAttributes = (StateAttributeMetadata)metadata;
                    metadataLabel = (from l in stateAttributes.OptionSet.Options
                                     where l.Value == optionsetvalue
                                     select l.Label).FirstOrDefault();
                    break;
            }
            if (metadataLabel != null)
            {
                fetchedLabel = metadataLabel.UserLocalizedLabel.Label;
            }

            return fetchedLabel;
        }

        public static int GetOptionSetValueValue(string entityName, string attributeName, string optionsetvaluelabel, IOrganizationService crmService)
        {
            int fetchedValue = 0;
            RetrieveAttributeRequest attributeRequest = new RetrieveAttributeRequest()
            {
                EntityLogicalName = entityName,
                LogicalName = attributeName,
                RetrieveAsIfPublished = false
            };
            RetrieveAttributeResponse response = (RetrieveAttributeResponse)crmService.Execute(attributeRequest);
            AttributeMetadata metadata = (AttributeMetadata)response.AttributeMetadata;
            string optionsetType = metadata.GetType().Name.ToLowerInvariant();
            int? metadataValue = 0;
            switch (optionsetType)
            {
                case "picklistattributemetadata":

                    PicklistAttributeMetadata picklistAttributes = (PicklistAttributeMetadata)metadata;
                    metadataValue = (from l in picklistAttributes.OptionSet.Options
                                     where l.Label.UserLocalizedLabel.Label.ToLowerInvariant() == optionsetvaluelabel.ToLowerInvariant()
                                     select l.Value).FirstOrDefault();
                    break;
                case "statusattributemetadata":
                    StatusAttributeMetadata statusAttributes = (StatusAttributeMetadata)metadata;
                    metadataValue = (from l in statusAttributes.OptionSet.Options
                                     where l.Label.UserLocalizedLabel.Label.ToLowerInvariant() == optionsetvaluelabel.ToLowerInvariant()
                                     select l.Value).FirstOrDefault();
                    break;
                case "stateattributemetadata":
                    StateAttributeMetadata stateAttributes = (StateAttributeMetadata)metadata;
                    metadataValue = (from l in stateAttributes.OptionSet.Options
                                     where l.Label.UserLocalizedLabel.Label.ToLowerInvariant() == optionsetvaluelabel.ToLowerInvariant()
                                     select l.Value).FirstOrDefault();
                    break;
                case "entitynameattributemetadata":
                    EntityNameAttributeMetadata entityNameAttributes = (EntityNameAttributeMetadata)metadata;
                    metadataValue = (from l in entityNameAttributes.OptionSet.Options
                                     where l.Label.UserLocalizedLabel.Label.ToLowerInvariant() == optionsetvaluelabel.ToLowerInvariant()
                                     select l.Value).FirstOrDefault();
                    break;
            }


            if (metadataValue != null)
            {
                fetchedValue = metadataValue.Value;
            }

            return fetchedValue;
        }


        public enum PluginStages
        {
            PreValidation = 10,
            PreOperation = 20,
            MainOperation = 30,
            PostOperation = 40
        }

        public class RecordForWorkflow
        {
            public string recordId { get; set; }
            public string workflowId { get; set; }
        }
        public class FieldMap
        {
            public string sourceField
            {
                get;
                set;
            }
            public string targetField
            {
                get;
                set;
            }
        }

        #endregion
    }
}