using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;

namespace Avtex.DRIVe
{
    /*
     * This plugin is triggered when a user creates an avtex_baatechnicalreview record with avtex_isfinalreview set to YES
     * The purpose is to generate the final report with the concatenated scores of all the completed reviews
     */


    //Helper class to store all of the multi-line strings (with name, email, and notes) that get concatenated onto the final review
    public class TextSummary
    {
        public string LogicalName = string.Empty;
        public string Data = string.Empty;//Used for the concatenation of the multiline text fields
    }

    //Helper class to store all of the score values from each review for a final average
    public class ScoreSummary
    {
        public string LogicalName = string.Empty;
        public int TotalScore;
        public int TotalEntries;
        public int AverageScore => TotalScore / TotalEntries;
    }
    public class CalculateFinalBAATechnicalReview : IPlugin
    {
        // Despite the name, this is the global plugin for BAATechnicalReview

        public void Execute(IServiceProvider serviceProvider)
        {
            var tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);
            try
            {
                // 5947
                Entity preimage = new Entity();
                Entity entity = new Entity();
                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
                {
                    entity = (Entity)context.InputParameters["Target"];
                }
                if (context.Stage == (int)PluginStages.PreOperation && (context.MessageName == "Create" || context.MessageName == "Update"))
                {
                    if (context.MessageName == "Update")
                    {
                        preimage = (from x in context.PreEntityImages
                                    select x.Value).FirstOrDefault();
                    }
                    string baaName = "";
                    if (entity.Contains("avtex_name"))
                    {
                        baaName = entity.GetAttributeValue<string>("avtex_name");
                    }
                    else if (preimage.Contains("avtex_name"))
                    {
                        baaName = preimage.GetAttributeValue<string>("avtex_name");
                    }
                    if (!string.IsNullOrEmpty(baaName))
                    {
                        int? baaRelevance = null;
                        int? baaTechMerits = null;
                        int? baaOfferorCapabilities = null;
                        if (entity.Contains("avtex_postrelevancescore") && entity["avtex_postrelevancescore"] != null)
                        {
                            baaRelevance = entity.GetAttributeValue<OptionSetValue>("avtex_postrelevancescore").Value;
                        }
                        else if (preimage.Contains("avtex_postrelevancescore") && preimage["avtex_postrelevancescore"] != null)
                        {
                            baaRelevance = preimage.GetAttributeValue<OptionSetValue>("avtex_postrelevancescore").Value;
                        }
                        if (baaRelevance.HasValue && baaRelevance.Value > 0 && !entity.Contains("avtex_relevancescore") && !preimage.Contains("avtex_relevancescore"))
                        {
                            // Initialize pre only if pre has no previous value
                            entity["avtex_relevancescore"] = new OptionSetValue() { Value = baaRelevance.Value };
                        }
                        //
                        if (entity.Contains("avtex_postmeritscore") && entity["avtex_postmeritscore"] != null)
                        {
                            baaTechMerits = entity.GetAttributeValue<OptionSetValue>("avtex_postmeritscore").Value;
                        }
                        else if (preimage.Contains("avtex_postmeritscore") && preimage["avtex_postmeritscore"] != null)
                        {
                            baaTechMerits = preimage.GetAttributeValue<OptionSetValue>("avtex_postmeritscore").Value;
                        }
                        if (baaTechMerits.HasValue && baaTechMerits.Value > 0 && !entity.Contains("avtex_technicalmeritscore") && !preimage.Contains("avtex_technicalmeritscore"))
                        {
                            // Initialize pre only if pre has no previous value
                            entity["avtex_technicalmeritscore"] = new OptionSetValue() { Value = baaTechMerits.Value };
                        }
                        //
                        if (entity.Contains("avtex_postcapabilityscore") && entity["avtex_postcapabilityscore"] != null)
                        {
                            baaOfferorCapabilities = entity.GetAttributeValue<OptionSetValue>("avtex_postcapabilityscore").Value;
                        }
                        else if (preimage.Contains("avtex_postcapabilityscore") && preimage["avtex_postcapabilityscore"] != null)
                        {
                            baaOfferorCapabilities = preimage.GetAttributeValue<OptionSetValue>("avtex_postcapabilityscore").Value;
                        }
                        if (baaOfferorCapabilities.HasValue && baaOfferorCapabilities.Value > 0 && !entity.Contains("avtex_offerorcapabilitiesscore") && !preimage.Contains("avtex_offerorcapabilitiesscore"))
                        {
                            // Initialize pre only if pre has no previous value
                            entity["avtex_offerorcapabilitiesscore"] = new OptionSetValue() { Value = baaOfferorCapabilities.Value };
                        }

                    }
                }

                // end 5947

                if (context.Stage == (int)PluginStages.PreOperation && (context.MessageName == "Create"))
                {

                    tracingService.Trace($"Begin Execution");

                    if (context.Depth > 1)
                    {
                        tracingService.Trace($"Depth is {context.Depth}. exiting");
                        return;
                    }


                    tracingService.Trace($"Depth: {context.Depth} caller: {context.InitiatingUserId}");

                    //return;

                    if (entity.LogicalName != "avtex_baatechnicalreview")
                    {
                        tracingService.Trace($"Entity must be 'avtex_baatechnicalreview'");
                        return;
                    }

                    if (!entity.Contains("avtex_isfinalreview"))
                    {
                        tracingService.Trace($"Error: Cannot find 'avtex_isfinalreview' field");
                        return;
                    }

                    if (!entity.Contains("avtex_submissionid"))
                    {
                        tracingService.Trace($"Error: Cannot find 'avtex_submissionid' field");
                        return;
                    }

                    var parentSubmission = (EntityReference)entity["avtex_submissionid"];

                    if (parentSubmission == null)
                    {
                        tracingService.Trace($"Error: parentSubmission is null");
                    }

                    var isFinalValue = (bool)entity["avtex_isfinalreview"];

                    if (!isFinalValue)
                    {
                        tracingService.Trace($"avtex_isfinalreview is false.");
                        return;
                    }
                    var callingUserId = context.InitiatingUserId;
                    tracingService.Trace($"calling User Id:{callingUserId}");
                    tracingService.Trace($"Parent Submission Id:{parentSubmission.Id}");
                    // 5947
                    // Get submission type
                    var submissionRecord = service.Retrieve("av_submission", entity.GetAttributeValue<EntityReference>("avtex_submissionid").Id, new ColumnSet(new string[] { "av_submissiontypeid" }));
                    var submissionTypeRecord = service.Retrieve("av_submissiontype", submissionRecord.GetAttributeValue<EntityReference>("av_submissiontypeid").Id, new ColumnSet(new string[] { "av_name" }));
                    if (submissionTypeRecord.GetAttributeValue<string>("av_name") == "BAA (White Paper)" ||
                        submissionTypeRecord.GetAttributeValue<string>("av_name") == "BAA (Full Proposal)" ||
                        submissionTypeRecord.GetAttributeValue<string>("av_name") == "BAA (Proposal)")
                    {
                        //
                        // 5428
                        FilterExpression filterTepChairType = new FilterExpression();
                        filterTepChairType.AddCondition("av_name", ConditionOperator.Equal, "TEP Chair");
                        var tepChairType = FetchMultipleRecords("av_assignmenttype", filterTepChairType, new ColumnSet(false), service).FirstOrDefault();
                        if (tepChairType != null)
                        {
                            FilterExpression filterTepChair = new FilterExpression();
                            filterTepChair.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                            filterTepChair.AddCondition("av_assignmenttypeid", ConditionOperator.Equal, tepChairType.Id);
                            filterTepChair.AddCondition("av_assignedtouserid", ConditionOperator.Equal, callingUserId);
                            var tepChairMatch = FetchMultipleRecords("av_workflowstepassignment", filterTepChair, new ColumnSet(false), service).FirstOrDefault();
                            if (tepChairMatch == null)
                            {
                                tracingService.Trace($"Error: tepuserid is not calling user");
                                throw new InvalidPluginExecutionException("You must be the TEP Chair to create the final Technical Review.");
                            }
                        }
                        else
                        {
                            tracingService.Trace("Invalid configuration: TEP Chair assignment type is missing.");
                            throw new InvalidPluginExecutionException("Invalid configuration: TEP Chair assignment type is missing.");
                        }
                        // end 5428
                    }
                    if (submissionTypeRecord.GetAttributeValue<string>("av_name") == "BAA (Market Research Abstract)")
                    {
                        FilterExpression filterPBC_or_POType = new FilterExpression();
                        filterPBC_or_POType.AddCondition("av_name", ConditionOperator.In, new string[] { "Program Branch Chief/Designee", "Program Officer" });
                        var pbc_or_poType = FetchMultipleRecords("av_assignmenttype", filterPBC_or_POType, new ColumnSet(false), service);
                        Guid[] pbc_or_poTypes = new Guid[pbc_or_poType.Count()];// Assumption that said assignment types exist
                        for (var i = 0; i < pbc_or_poType.Count(); i++)
                        {
                            pbc_or_poTypes[i] = pbc_or_poType[i].Id;
                        }
                        FilterExpression filterPBC_or_PO = new FilterExpression();
                        filterPBC_or_PO.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                        filterPBC_or_PO.AddCondition("av_assignedtouserid", ConditionOperator.Equal, callingUserId);
                        filterPBC_or_PO.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, pbc_or_poTypes));
                        var pbc_or_poMatch = FetchMultipleRecords("av_workflowstepassignment", filterPBC_or_PO, new ColumnSet(false), service).FirstOrDefault();
                        if (pbc_or_poMatch == null)
                        {
                            tracingService.Trace($"Error: PBC or PO is not calling user");
                            throw new InvalidPluginExecutionException("You must be the 'Program Branch Chief/Designee' or 'Program Officer' to create the Final Technical Review.");
                        }

                    }
                    // 5947
                    // COI Validation
                    // 
                    // First check if current user is excluded from COI
                    bool isExcluded = CheckIfExcluded(new EntityReference() { LogicalName = "systemuser", Id = context.InitiatingUserId },
                    parentSubmission.Id, tracingService, service);
                    if (!isExcluded)
                    {
                        var callingUserCOIQuery = new QueryExpression
                        {
                            EntityName = "av_coiassessment",
                            NoLock = true,
                            ColumnSet = new ColumnSet(new string[] { "avtex_overallstatus" }),
                            Criteria =
                    {
                        Filters =
                        {
                            new FilterExpression
                            {
                                FilterOperator = LogicalOperator.And,
                                Conditions =
                                {
                                    new ConditionExpression("av_submissionid", ConditionOperator.Equal, parentSubmission.Id),
                                    new ConditionExpression("av_userid", ConditionOperator.Equal, callingUserId)
                                }
                            }
                        }

                    }
                        };
                        var COIResults = service.RetrieveMultiple(callingUserCOIQuery)?.Entities;

                        if (COIResults == null || COIResults.Count != 1)
                        {
                            tracingService.Trace($"no matching COI record for caller");
                            throw new InvalidPluginExecutionException("Error: Unable to find a valid COI Assessment record");
                        }

                        var COIResult = COIResults[0];
                        if (!COIResult.Contains("avtex_overallstatus"))
                        {
                            tracingService.Trace($"no overall status on COI Asssessment");
                            throw new InvalidPluginExecutionException("Error: Unable to find a valid COI Assessment record");
                        }

                        var COIStatus = (OptionSetValue)COIResult["avtex_overallstatus"];
                        tracingService.Trace($"COIStatus {COIStatus}");

                        //av_coiassessment.avtex_overallstatus

                        //Status must be no conflict or override conflict to proceed
                        var coiStatusLabel = GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", COIStatus.Value, service);
                        if (coiStatusLabel != "No Conflict" && coiStatusLabel != "Override Conflict")
                        {
                            tracingService.Trace($"COI Asssessment has the wrong overall status: {coiStatusLabel}");
                            throw new InvalidPluginExecutionException("Error: The Conflict Of Interest Assessment must be completed and indicate no conflict before proceeding.");
                        }
                    }
                    // Create exception list for all Technical Review Observers
                    Guid[] excludedReviewers = new Guid[0];
                    FilterExpression filterSubmissionAssignmentType = new FilterExpression();
                    filterSubmissionAssignmentType.AddCondition("av_name", ConditionOperator.Equal, "Technical Review Observer");
                    var observerType = FetchMultipleRecords("av_assignmenttype", filterSubmissionAssignmentType, new ColumnSet(false), service).FirstOrDefault();
                    if (observerType != null)
                    {
                        tracingService.Trace("Assignmenty type found: Technical Review Observer");
                        FilterExpression filterSubmissionAssignments = new FilterExpression();
                        filterSubmissionAssignments.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                        filterSubmissionAssignments.AddCondition("av_assignmenttypeid", ConditionOperator.Equal, observerType.Id);
                        excludedReviewers = FetchMultipleRecords("av_workflowstepassignment", filterSubmissionAssignments, new ColumnSet(new string[] { "av_assignedtouserid" }), service).Select(x => x.GetAttributeValue<EntityReference>("av_assignedtouserid").Id).ToArray();
                    }


                    FilterExpression filterBAA = new FilterExpression();
                    filterBAA.AddCondition("avtex_submissionid", ConditionOperator.Equal, parentSubmission.Id);
                    if (excludedReviewers.Count() > 0)
                    {
                        filterBAA.AddCondition(new ConditionExpression("ownerid", ConditionOperator.NotIn, excludedReviewers));
                        foreach (var singleUser in excludedReviewers)
                        {
                            tracingService.Trace("Excluded user id: {0}", singleUser);
                        }
                    }


                    //Technical Review Score (Global Optionset):
                    //Poor = 1
                    //Fair = 2
                    //Good = 3
                    //Excellent = 4

                    //


                    //1. Average the final scores
                    //2. Concatenate the multiline text fields


                    //list of fields (by logical name) that will be concatenated on the final review
                    var concatFields = new List<TextSummary>();
                    // 6174
                    if (submissionTypeRecord.GetAttributeValue<string>("av_name") == "BAA (Market Research Abstract)" || submissionTypeRecord.GetAttributeValue<string>("av_name") == "BAA (Proposal)")
                    {
                        concatFields.Add(new TextSummary { LogicalName = "avtex_additionalcommentscontinuation" });
                    }
                    // end 6174
                    concatFields.Add(new TextSummary { LogicalName = "avtex_relevancestrengths" });
                    concatFields.Add(new TextSummary { LogicalName = "avtex_relevanceweaknesses" });
                    concatFields.Add(new TextSummary { LogicalName = "avtex_relevancedeficiencies" });
                    concatFields.Add(new TextSummary { LogicalName = "avtex_relevancediscussion" });

                    concatFields.Add(new TextSummary { LogicalName = "avtex_technicalmeritstrengths" });
                    concatFields.Add(new TextSummary { LogicalName = "avtex_technicalmeritweaknesses" });
                    concatFields.Add(new TextSummary { LogicalName = "avtex_technicalmeritdeficiencies" });
                    concatFields.Add(new TextSummary { LogicalName = "avtex_technicalmeritdiscussion" });

                    concatFields.Add(new TextSummary { LogicalName = "avtex_offerorstrengths" });
                    concatFields.Add(new TextSummary { LogicalName = "avtex_offerorweaknesses" });
                    concatFields.Add(new TextSummary { LogicalName = "avtex_offerordeficiencies" });
                    concatFields.Add(new TextSummary { LogicalName = "avtex_offerordiscussion" });

                    concatFields.Add(new TextSummary { LogicalName = "avtex_reviewsummary" });
                    concatFields.Add(new TextSummary { LogicalName = "avtex_responsefeedback" });
                    var technicalReviewsResults = FetchMultipleRecords("avtex_baatechnicalreview", filterBAA, new ColumnSet(true), service);
                    //7884 Allow calculation if at least 1 review has been finalized
                    int finalizedReviews = technicalReviewsResults.Where(x => x.GetAttributeValue<OptionSetValue>("avtex_reviewstatus").Value == 3).Count();
                    if (finalizedReviews == 0)
                    {
                        tracingService.Trace("At least one review needs to be finalized");
                        throw new InvalidPluginExecutionException("Error: Cannot create the final review: At least one review needs to be finalized");
                    }
                    else
                    {
                        tracingService.Trace("Calculation will be performed for {0} reviews", finalizedReviews);
                    }
                    // end 7884

                    //list of fields (by logical name) that will be averaged on the final review
                    var averageFields = new List<ScoreSummary>();
                    //pre-meeting
                    averageFields.Add(new ScoreSummary { LogicalName = "avtex_relevancescore" });
                    averageFields.Add(new ScoreSummary { LogicalName = "avtex_technicalmeritscore" });
                    averageFields.Add(new ScoreSummary { LogicalName = "avtex_offerorcapabilitiesscore" });
                    //post-meeting
                    averageFields.Add(new ScoreSummary { LogicalName = "avtex_postrelevancescore" });
                    averageFields.Add(new ScoreSummary { LogicalName = "avtex_postmeritscore" });
                    averageFields.Add(new ScoreSummary { LogicalName = "avtex_postcapabilityscore" });

                    if (technicalReviewsResults == null || technicalReviewsResults.Count == 0)
                    {
                        tracingService.Trace($"no results found for technical reviews");
                        throw new InvalidPluginExecutionException("Error: Cannot create the final review: No existing reviews found.");
                    }


                    foreach (var review in technicalReviewsResults)
                    {
                        if (review.GetAttributeValue<OptionSetValue>("avtex_reviewstatus").Value == 3)//7884
                        {
                            tracingService.Trace("Processing {0}", review.Id);
                            // US9617 - Include processing for external reviewers
                            EntityReference owner;
                            Entity ownerRecord;
                            string ownerFullName = "";
                            string ownerEmail = "";
                            if (review.Contains("avtex_contacteditid") && review["avtex_contacteditid"] != null)
                            {
                                owner = (EntityReference)review["avtex_contacteditid"];
                                ownerRecord = service.Retrieve("contact", owner.Id, new ColumnSet(new string[] { "fullname", "emailaddress1" }));
                                ownerFullName = ownerRecord["fullname"].ToString();
                                ownerEmail = ownerRecord["emailaddress1"].ToString();
                            }
                            else
                            {
                                owner = (EntityReference)review["owninguser"];
                                ownerRecord = service.Retrieve("systemuser", owner.Id, new ColumnSet(new string[] { "fullname", "internalemailaddress" }));
                                ownerFullName = ownerRecord["fullname"].ToString();
                                ownerEmail = ownerRecord["internalemailaddress"].ToString();
                            }
                            if (review.Contains("avtex_isfinalreview") && (bool)review["avtex_isfinalreview"] == true)
                            {
                                tracingService.Trace($"final review exists");
                                throw new InvalidPluginExecutionException("Error: The final review record has already been created.");
                            }


                            if (!review.Contains("avtex_reviewstatus"))
                            {
                                tracingService.Trace($"avtex_reviewstatus field does not exist");
                                return;
                            }

                            //concatenate each review field
                            foreach (var summaryField in concatFields)
                            {
                                if (!review.Contains(summaryField.LogicalName))
                                {
                                    continue;
                                }

                                summaryField.Data += $"{ownerFullName} ({ownerEmail})\n{(string)review[summaryField.LogicalName]}\n\n";
                            }

                            //add up each score

                            foreach (var scoreField in averageFields)
                            {
                                //score fields are required
                                if (!review.Contains(scoreField.LogicalName))
                                {
                                    tracingService.Trace($"Fatal error: Review is missing the score field '{scoreField.LogicalName}'");
                                    throw new InvalidPluginExecutionException($"Fatal Error: The Review with ID '{review.Id}' is missing the scoring field '{scoreField.LogicalName}'.");
                                }

                                scoreField.TotalScore += ((OptionSetValue)review[scoreField.LogicalName]).Value;
                                scoreField.TotalEntries++;
                            }
                        }
                    }

                    //update the final review to include the data from the concatenated text fieldss
                    foreach (var summaryField in concatFields)
                    {
                        if (summaryField.Data.Length <= 0)
                        {
                            continue;
                        }
                        entity[summaryField.LogicalName] = summaryField.Data.Substring(0, summaryField.Data.Length - 2);
                    }

                    //update the final review to include the data from the averaged scores
                    foreach (var scoreField in averageFields)
                    {
                        entity[scoreField.LogicalName] = new OptionSetValue(scoreField.AverageScore);
                    }

                    tracingService.Trace($"end");


                }

                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Create"))
                {

                    tracingService.Trace("POST Create BaaTechRev");
                    if (entity.Contains("avtex_submissionid"))
                    {
                        // 1661
                        // 5261
                        FilterExpression filterSharedRoles = new FilterExpression();
                        filterSharedRoles.AddCondition("statecode", ConditionOperator.Equal, 0);
                        filterSharedRoles.AddCondition("av_name", ConditionOperator.In,
                            new string[] { "Program Branch Chief/Designee", "SSEB", "SSA" });
                        Guid[] sharedRoles = FetchMultipleRecords("av_assignmenttype", filterSharedRoles, new ColumnSet(false), service).Select(x => x.Id).ToArray();
                        FilterExpression filterReviewTeam = new FilterExpression();
                        filterReviewTeam.AddCondition("av_submissionid", ConditionOperator.Equal, entity.GetAttributeValue<EntityReference>("avtex_submissionid").Id);
                        filterReviewTeam.AddCondition(new ConditionExpression("av_assignmenttypeid", ConditionOperator.In, sharedRoles));
                        List<EntityReference> shareCandidates = FetchMultipleRecords("av_workflowstepassignment", filterReviewTeam, new ColumnSet(new string[] { "av_assignedtouserid" }), service).Select(x => x.GetAttributeValue<EntityReference>("av_assignedtouserid")).ToList();
                        // end 5261
                        tracingService.Trace("Submission {0}", entity.GetAttributeValue<EntityReference>("avtex_submissionid").Id);

                        tracingService.Trace("Candidates found: {0}", shareCandidates.Count);
                        foreach (var singleCandidate in shareCandidates)
                        {
                            if (VerifyUserCOI(singleCandidate, entity.GetAttributeValue<EntityReference>("avtex_submissionid"), service, tracingService))
                            {
                                ShareRecord(context.PrimaryEntityId, singleCandidate, service, tracingService);
                            }
                        }
                    }

                }
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        private void ShareRecord(Guid primaryEntityId, EntityReference singleCandidate, IOrganizationService service, ITracingService tracingService)
        {
            tracingService.Trace("About to share with {0}", singleCandidate.Id);
            PrincipalAccess userAccess = new PrincipalAccess();
            userAccess.Principal = singleCandidate;
            userAccess.AccessMask = AccessRights.ReadAccess;
            GrantAccessRequest accessRequest = new GrantAccessRequest();
            accessRequest.PrincipalAccess = userAccess;
            accessRequest.Target = new EntityReference() { LogicalName = "avtex_baatechnicalreview", Id = primaryEntityId };
            service.Execute(accessRequest);
            tracingService.Trace("Share successful");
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

        public static string GetOptionSetValueLabel(string entityName, string attributeName, int optionsetvalue, IOrganizationService crmService)
        {
            string fetchedLabel = String.Empty;
            RetrieveAttributeRequest attributeRequest = new RetrieveAttributeRequest()
            {
                EntityLogicalName = entityName,
                LogicalName = attributeName,
                RetrieveAsIfPublished = true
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

        private bool CheckIfExcluded(EntityReference entityReference, Guid entityId, ITracingService tracer, IOrganizationService service)
        {
            // 1624
            Entity entity = service.Retrieve("av_submission", entityId, new ColumnSet(false));
            return CheckIfExcluded(entityReference, entity, tracer, service);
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

            // 1562 verify membership to "Contracting Group"
            tracer.Trace($"Verifying team membership: {entityReference.Id}");
            if (VerifyMembershipContractingGroupTeam(entityReference, service))
            {
                isExcluded = true;
            }
            tracer.Trace($"Is Excluded: {isExcluded}");

            return isExcluded;
        }

        public bool VerifyUserCOI(EntityReference userReference, EntityReference submissionReference, IOrganizationService service, ITracingService tracer)
        {
            bool coiVerified = false;
            // Check if user does have a COI or needs to create one
            //
            FilterExpression filterCOI = new FilterExpression();
            filterCOI.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterCOI.AddCondition("av_submissionid", ConditionOperator.Equal, submissionReference.Id);
            filterCOI.AddCondition("av_userid", ConditionOperator.Equal, userReference.Id);
            var associatedCOI = FetchMultipleRecords("av_coiassessment", filterCOI, new ColumnSet(new string[] { "avtex_overallstatus" }), service).FirstOrDefault();
            if (associatedCOI == null)
            {
                tracer.Trace("No COI record for {0}", userReference.Id);
            }
            else
            {
                tracer.Trace("COI found");
                if (associatedCOI.Contains("avtex_overallstatus"))
                {
                    var coiStatus = GetOptionSetValueLabel("av_coiassessment", "avtex_overallstatus", associatedCOI.GetAttributeValue<OptionSetValue>("avtex_overallstatus").Value, service);
                    if (coiStatus != "No Conflict" && coiStatus != "Override Conflict")
                    {
                        tracer.Trace("No COI verified for {0}", userReference.Id);
                    }
                    else
                    {
                        coiVerified = true;
                        tracer.Trace("COI verified found for {0}", userReference.Id);
                    }
                }
                else
                {
                    tracer.Trace("No COI record with a response for {0}", userReference.Id);
                }
            }

            return coiVerified;
        }

        public bool VerifyMembershipContractingGroupTeam(EntityReference userReference, IOrganizationService service)
        {
            bool isMember = false;
            FilterExpression filterTeam = new FilterExpression();
            filterTeam.AddCondition("name", ConditionOperator.Equal, "Contracting Group");
            var teamRecord = FetchMultipleRecords("team", filterTeam, new ColumnSet(false), service).FirstOrDefault();
            if (teamRecord != null)
            {
                FilterExpression filterMembership = new FilterExpression();
                filterMembership.AddCondition("teamid", ConditionOperator.Equal, teamRecord.Id);
                filterMembership.AddCondition("systemuserid", ConditionOperator.Equal, userReference.Id);
                var membershipRecord = FetchMultipleRecords("teammembership", filterMembership, new ColumnSet(false), service).FirstOrDefault();
                if (membershipRecord != null)
                {
                    isMember = true;
                }
            }
            else
            {
                throw new InvalidPluginExecutionException("'Contracting Group' team has not been configured. Please consult with your System Administrator.");
            }

            return isMember;
        }

        public enum PluginStages
        {
            PreValidation = 10,
            PreOperation = 20,
            MainOperation = 30,
            PostOperation = 40
        }

        #endregion
    }
}