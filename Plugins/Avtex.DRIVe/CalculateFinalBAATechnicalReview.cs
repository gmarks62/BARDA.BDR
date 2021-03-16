using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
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
        public void Execute(IServiceProvider serviceProvider)
        {
            var tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity entity)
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

                var parentSubmissionData = service.Retrieve("av_submission", parentSubmission.Id, new ColumnSet(new string[] { "avtex_tepuserid" }));

                if(parentSubmissionData == null)
                {
                    tracingService.Trace($"Error: Unable to retrieve the parent submission");
                    throw new InvalidPluginExecutionException("Error: Unable to retrieve the parent submission record.");
                }

                if(!parentSubmissionData.Contains("avtex_tepuserid"))
                {
                    tracingService.Trace($"Error: tepuserid is null (No TEP Chair assigned)");
                    throw new InvalidPluginExecutionException("The TEP Chair is not assigned.");
                }

                var tepChairEntityReference = (EntityReference)parentSubmissionData["avtex_tepuserid"];

                if(tepChairEntityReference.Id != callingUserId)
                {
                    tracingService.Trace($"Error: tepuserid is not calling user");
                    throw new InvalidPluginExecutionException("You must be the TEP Chair to create the final Technical Review.");
                }

                // COI Validation
                // 
                // First check if current user is excluded from COI
                bool isExcluded = CheckIfExcluded(new EntityReference() { LogicalName = "systemuser", Id = context.UserId }, 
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
                        tracingService.Trace($"COI Asssessment has the wrong overall status");
                        throw new InvalidPluginExecutionException("Error: The Conflict Of Interest Assessment must be completed and indicate no conflict before proceeding.");
                    }
                }
                // Create exception list for all Tecnical Review Observers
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
                //Query all BAA technical review records related to the same parent submission
                //In this case we do want the entire columnset as we're going to be processing nearly all of the data points on these line items
                //var technicalReviewsQuery = new QueryExpression
                //{
                //    EntityName = "avtex_baatechnicalreview",
                //    NoLock = true,
                //    ColumnSet = new ColumnSet(true),
                //    Criteria =
                //    {
                //        Filters =
                //        {
                //            new FilterExpression
                //            {
                //                FilterOperator = LogicalOperator.And,
                //                Conditions =
                //                {
                //                    new ConditionExpression("avtex_submissionid", ConditionOperator.Equal, parentSubmission.Id),
                //                    new ConditionExpression("ownerid", ConditionOperator.NotIn, excludedReviewers)
                //                }
                //            }
                //        }

                //    }
                //};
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

                //var technicalReviewsResults = service.RetrieveMultiple(technicalReviewsQuery)?.Entities;
                var technicalReviewsResults = FetchMultipleRecords("avtex_baatechnicalreview", filterBAA, new ColumnSet(true), service);

                if (technicalReviewsResults == null || technicalReviewsResults.Count == 0)
                {
                    tracingService.Trace($"no results found for technical reviews");
                    throw new InvalidPluginExecutionException("Error: Cannot create the final review: No existing reviews found.");
                }


                foreach(var review in technicalReviewsResults)
                {
                    tracingService.Trace("Processing {0}", review.Id);
                    var owner = (EntityReference)review["owninguser"];
                    var ownerRecord = service.Retrieve("systemuser", owner.Id, new ColumnSet(new string[] { "fullname", "internalemailaddress" }));
                    var ownerFullName = ownerRecord["fullname"];
                    var ownerEmail = ownerRecord["internalemailaddress"];

                    if (review.Contains("avtex_isfinalreview") && (bool)review["avtex_isfinalreview"] == true)
                    {
                        tracingService.Trace($"final review exists");
                        throw new InvalidPluginExecutionException("Error: The final review record has already been created.");
                    }


                    if(!review.Contains("avtex_reviewstatus"))
                    {
                        tracingService.Trace($"avtex_reviewstatus field does not exist");
                        return;
                    }

                    var reviewStatus = ((OptionSetValue)review["avtex_reviewstatus"])?.Value;
                    if (reviewStatus == null || reviewStatus != 3)
                    {
                        tracingService.Trace($"unfinished reviews exist");
                        throw new InvalidPluginExecutionException($"Error: The final review cannot be started until all post-meeting scores have been recorded.");
                    }

                    //concatenate each review field
                    foreach (var summaryField in concatFields)
                    {
                        if(!review.Contains(summaryField.LogicalName))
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

                //update the final review to include the data from the concatenated text fieldss
                foreach (var summaryField in concatFields)
                {
                    if(summaryField.Data.Length <= 0)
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
            Entity entity = service.Retrieve("av_submission", entityId, new ColumnSet(new string[] { "avtex_contractingbranchchiefuserid", "avtex_programbranchchiefuserid", "avtex_contractingofficeruserid", "avtex_costreviewer", "avtex_sseb", "avtex_ssa", "avtex_tepuserid" }));
            return CheckIfExcluded(entityReference, entity, tracer);
        }

        private bool CheckIfExcluded(EntityReference entityReference, Entity entity, ITracingService tracer)
        {
            // 1624
            bool isExcluded = false;
            List<Guid> shouldExclude = new List<Guid>();
            List<Guid> shouldInclude = new List<Guid>();
            Guid contractingBranchChief = new Guid();
            if (entity.Contains("avtex_contractingbranchchiefuserid"))
            {
                contractingBranchChief = entity.GetAttributeValue<EntityReference>("avtex_contractingbranchchiefuserid").Id;
                shouldExclude.Add(contractingBranchChief);
            }
            Guid programBranchChief = new Guid();
            if (entity.Contains("avtex_programbranchchiefuserid"))
            {
                programBranchChief = entity.GetAttributeValue<EntityReference>("avtex_programbranchchiefuserid").Id;
                shouldInclude.Add(programBranchChief);
            }
            Guid contractingOfficer = new Guid();
            if (entity.Contains("avtex_contractingofficeruserid"))
            {
                contractingOfficer = entity.GetAttributeValue<EntityReference>("avtex_contractingofficeruserid").Id;
                shouldExclude.Add(contractingOfficer);
            }
            Guid costReviewer = new Guid();
            if (entity.Contains("avtex_costreviewer"))
            {
                costReviewer = entity.GetAttributeValue<EntityReference>("avtex_costreviewer").Id;
                shouldExclude.Add(costReviewer);
            }
            Guid seeb = new Guid();
            if (entity.Contains("avtex_sseb"))
            {
                seeb = entity.GetAttributeValue<EntityReference>("avtex_sseb").Id;
                shouldInclude.Add(seeb);
            }
            Guid saa = new Guid();
            if (entity.Contains("avtex_ssa"))
            {
                saa = entity.GetAttributeValue<EntityReference>("avtex_ssa").Id;
                shouldInclude.Add(saa);
            }
            Guid tepChair = new Guid();
            if (entity.Contains("avtex_tepuserid"))
            {
                tepChair = entity.GetAttributeValue<EntityReference>("avtex_tepuserid").Id;
                shouldInclude.Add(tepChair);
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


        #endregion
    }
}
