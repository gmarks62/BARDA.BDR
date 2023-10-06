using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace WorkflowStep
{
    public class WorkflowStepPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public WorkflowStepPlugin(string unsecureConfig, string secureConfig)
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
                //
                Entity entity = (Entity)context.InputParameters["Target"];
                Entity preimagePre = new Entity();
                Entity preimagePost = new Entity();

                //// FOR DBUGGING
                //foreach (var singleAttribute in entity.Attributes)
                //{
                //    if (singleAttribute.Value != null)
                //    {
                //        if (singleAttribute.Value.GetType().Name.ToLower().IndexOf("entityreference") == -1)
                //        {
                //            tracer.Trace("{0}:{1}", singleAttribute.Key, singleAttribute.Value);
                //        }
                //        else
                //        {
                //            tracer.Trace("{0}:{1}", singleAttribute.Key, ((EntityReference)singleAttribute.Value).Id);
                //        }
                //    }
                //}
                //// END DEBUGGING

                if (context.MessageName == "Update" && context.Stage == (int)PluginStages.PreOperation)
                {
                    if (context.PreEntityImages.Contains("preimagePre") && context.PreEntityImages["preimagePre"] is Entity)

                        preimagePre = (Entity)context.PreEntityImages["preimagePre"];

                }
                if (context.MessageName == "Update" && context.Stage == (int)PluginStages.PostOperation)
                {
                    if (context.PreEntityImages.Contains("preimagePost") && context.PreEntityImages["preimagePost"] is Entity)

                        preimagePost = (Entity)context.PreEntityImages["preimagePost"];

                }

                // Pre-Operation Update
                // Store execution time in business days. This calculation is additive in cases where the current step is rejected and reprocessed.
                if (context.Stage == (int)PluginStages.PreOperation && context.MessageName == "Update")
                {
                    if (entity.Contains("av_iscompleted") && context.Depth < 3)
                    {
                        tracer.Trace("Pre Update - Iteration {0}", context.Depth.ToString());
                        //var activeStatus = GetOptionSetValueValue("av_workflowstep", "av_iscompleted", "Currently Active", service);
                        if (entity.Contains("av_iscompleted") && !entity.GetAttributeValue<bool>("av_currentlyactive"))
                        {
                            var previousExecution = 0;
                            if (preimagePre.Contains("av_executiontime") && (int)preimagePre["av_executiontime"] != 0)
                            {
                                previousExecution = (int)preimagePre["av_executiontime"];
                            }
                            var currentTime = DateTime.UtcNow;
                            var lastExecution = CalculateBusinessDays(preimagePre.GetAttributeValue<DateTime>("av_datestarted"), currentTime, service);
                            tracer.Trace("Last execution time: {0} days", lastExecution.ToString());
                            // update executionTime
                            entity["av_executiontime"] = previousExecution + lastExecution;
                            entity["av_dateended"] = currentTime;
                            entity["av_currentlyactive"] = false;
                            // 930
                            entity["avtex_responder"] = new EntityReference() { LogicalName = "systemuser", Id = context.InitiatingUserId };// Since we are using a service account, we use the initiating user
                        }
                    }
                    // 4507 - Removed since submissions use multiple reviewers
                    // 2049 - Assign reviewer based on optional filter
                    //if (entity.Contains("av_currentlyactive") && entity.GetAttributeValue<bool>("av_currentlyactive"))
                    //{
                    //    if (preimagePre.Contains("avtex_dispositionoptionalfilter") && preimagePre.GetAttributeValue<EntityReference>("avtex_dispositionoptionalfilter") != null)
                    //    {
                    //        var associatedField = service.Retrieve(preimagePre.GetAttributeValue<EntityReference>("avtex_dispositionoptionalfilter").LogicalName, preimagePre.GetAttributeValue<EntityReference>("avtex_dispositionoptionalfilter").Id, new ColumnSet(new string[] { "avtex_logicalname" }));
                    //        if (associatedField.Contains("avtex_logicalname") && !string.IsNullOrEmpty(associatedField.GetAttributeValue<string>("avtex_logicalname")))
                    //        {
                    //            var associatedSubmission = service.Retrieve(preimagePre.GetAttributeValue<EntityReference>("av_submissionid").LogicalName, preimagePre.GetAttributeValue<EntityReference>("av_submissionid").Id, new ColumnSet(new string[] { associatedField.GetAttributeValue<string>("avtex_logicalname") }));
                    //            if (associatedSubmission.Contains(associatedField.GetAttributeValue<string>("avtex_logicalname")) && associatedSubmission.GetAttributeValue<EntityReference>(associatedField.GetAttributeValue<string>("avtex_logicalname"))!= null)
                    //            {
                    //                entity["avtex_reviewerid"] = associatedSubmission.GetAttributeValue<EntityReference>(associatedField.GetAttributeValue<string>("avtex_logicalname"));
                    //            }
                    //        }
                    //    }
                    //}
                }

                // Post-Operation/Create/Update
                if (context.Stage == (int)PluginStages.PostOperation && (context.MessageName == "Create" || context.MessageName == "Update"))
                {
                    tracer.Trace("Post {0} for WorkflowStep", context.MessageName);

                    //
                    EntityReference parentSubmission = new EntityReference();
                    if (!entity.Contains("av_submissionid") || entity.GetAttributeValue<EntityReference>("av_submissionid") == null)
                    {
                        parentSubmission = preimagePost.GetAttributeValue<EntityReference>("av_submissionid");
                        tracer.Trace("Got submission id from preimage - ID: {0}", parentSubmission.Id.ToString());
                    }
                    else
                    {
                        tracer.Trace("Got submission id from entity");
                        parentSubmission = entity.GetAttributeValue<EntityReference>("av_submissionid");
                    }

                    // Completed Status
                    //tracer.Trace("Completion Check - Depth: {0}", context.Depth);
                    if (context.MessageName == "Update" && entity.Contains("av_iscompleted") &&
                        entity.GetAttributeValue<OptionSetValue>("av_iscompleted") != null && context.Depth < 4)
                    {
                        string completedStatus = GetOptionSetValueLabel("av_workflowstep", "av_iscompleted", entity.GetAttributeValue<OptionSetValue>("av_iscompleted").Value, service);
                        // 2604 - Enforce team membership
                        // 7494 
                        Guid templatedId = new Guid();
                        if (preimagePost.Contains("av_workflowtemplateid") && preimagePost.GetAttributeValue<EntityReference>("av_workflowtemplateid") != null)
                        {
                            templatedId = preimagePost.GetAttributeValue<EntityReference>("av_workflowtemplateid").Id;
                            tracer.Trace("Original wTemplate fetch: {0}", templatedId);
                        }
                        else
                        {
                            templatedId = FetchWorkflowTemplate(parentSubmission.Id, preimagePost.GetAttributeValue<string>("av_name"), service).Id;
                            tracer.Trace("Restored wTemplate fetch: {0}", templatedId);
                        }
                        FilterExpression filterAuthorization = new FilterExpression();
                        filterAuthorization.AddCondition("av_workflowtemplateid", ConditionOperator.Equal, templatedId);
                        bool isAuthorized = false;
                        var authorizationList = FetchMultipleRecords("av_authorization", filterAuthorization, new ColumnSet(new string[] { "av_teamid", "av_dispositionstatus" }), service);
                        if (authorizationList.Count == 0)
                        {
                            isAuthorized = true;
                        }
                        else
                        {
                            tracer.Trace("Disposition has authorization teams");
                            // verify user's team membership and authorized answer.
                            FilterExpression filterMembership = new FilterExpression();
                            filterMembership.AddCondition("systemuserid", ConditionOperator.Equal, context.InitiatingUserId);
                            var teamMembershipList = FetchMultipleRecords("teammembership", filterMembership, new ColumnSet(new string[] { "teamid" }), service);
                            foreach (var teamMembership in teamMembershipList)
                            {
                                if (isAuthorized)
                                {
                                    break;
                                }
                                foreach (var singleAuthorization in authorizationList)
                                {
                                    string allowedResponse = GetOptionSetValueLabel("av_authorization", "av_dispositionstatus", singleAuthorization.GetAttributeValue<OptionSetValue>("av_dispositionstatus").Value, service);
                                    if (allowedResponse == completedStatus && singleAuthorization.GetAttributeValue<EntityReference>("av_teamid").Id == teamMembership.GetAttributeValue<Guid>("teamid"))
                                    {
                                        isAuthorized = true;
                                        break;
                                    }
                                }
                            }
                            if (!isAuthorized)
                            {
                                throw new Exception("Not authorized to edit this disposition.");
                            }

                        }
                        // end 2604
                        //bool areRequiredQuestionsAnswered = VerifyRequiredQuestionsAnswered(context, tracer, service);
                        //if (areRequiredQuestionsAnswered)
                        //{
                        tracer.Trace("Either no required questions or all required questions answered");
                        tracer.Trace("Post Op - Iteration {0}", context.Depth.ToString());
                        if (entity.GetAttributeValue<OptionSetValue>("av_iscompleted") == null)
                        {
                            tracer.Trace("av_iscompleted is null");
                        }
                        else
                        {
                            tracer.Trace("Completion status = {0}", entity.GetAttributeValue<OptionSetValue>("av_iscompleted").Value.ToString());
                        }


                        if (completedStatus == "Acceptable" || completedStatus == "Yes")
                        {
                            // Step was completed
                            tracer.Trace("Step was completed");
                            // Find next step in sequence
                            var nextStep = preimagePost.GetAttributeValue<int>("av_nextstep");
                            // Initialize share variable that indicates that any changes created here should not be evaluated against the read-only verification routine
                            MoveToNextStep(tracer, service, preimagePost, nextStep);

                        }
                        else if (completedStatus == "Unacceptable" || completedStatus == "No")
                        {
                            // step was rejected
                            tracer.Trace("Step was rejected");
                            // verify if there's a step to go to when rejected
                            if (preimagePost.Contains("av_nextsteponrejection") && preimagePost.GetAttributeValue<int>("av_nextsteponrejection") != 0)
                            {
                                var nextStepOnRejection = preimagePost.GetAttributeValue<int>("av_nextsteponrejection");
                                // Initialize share variable that indicates that any changes created here should not be evaluated against the read-only verification routine
                                MoveToNextStep(tracer, service, preimagePost, nextStepOnRejection);
                            }
                        }
                        //}
                        //else
                        //{
                        //    // At least one required question was not responded
                        //    throw new InvalidPluginExecutionException("At least one required question has not been answered. Please review them and try again.");
                        //}
                    }
                    // Date started
                    if (entity.Contains("av_datestarted"))
                    {
                        int offset = 0;
                        if (entity.Contains("av_maximumduration"))
                        {
                            offset = entity.GetAttributeValue<int>("av_maximumduration");
                        }
                        else
                        {
                            if (preimagePost.Contains("av_maximumduration"))
                            {
                                offset = preimagePost.GetAttributeValue<int>("av_maximumduration");
                            }
                        }

                        DateTime newDeadline = AddBusinessDays(entity.GetAttributeValue<DateTime>("av_datestarted"), offset, service);
                        Entity updatedWorkflowStep = new Entity(entity.LogicalName);
                        updatedWorkflowStep.Id = entity.Id;
                        updatedWorkflowStep["av_deadline"] = newDeadline;
                        //var newIscompletedStatus = GetOptionSetValueValue("av_workflowstep", "av_iscompleted", "Currently Active", service);
                        updatedWorkflowStep["av_currentlyactive"] = true;
                        service.Update(updatedWorkflowStep);
                        tracer.Trace("Workflowstep deadline updated");
                        // find parent submission and update the CurrentStepDeadline
                        EntityReference workflowId = new EntityReference();
                        EntityReference stepId = new EntityReference();
                        EntityReference submissionReference = new EntityReference();
                        Entity updatedsubmission = new Entity("av_submission");
                        if (context.MessageName == "Create")
                        {
                            if (entity.Contains("av_submissionid"))
                            {
                                submissionReference = entity.GetAttributeValue<EntityReference>("av_submissionid");
                            }
                            workflowId = entity.GetAttributeValue<EntityReference>("av_workflowid");
                            stepId = entity.GetAttributeValue<EntityReference>("av_processstageid");
                            updatedsubmission["processid"] = workflowId.Id; // synch BPF - REMEMBER to use GUIDs for these
                            updatedsubmission["stageid"] = stepId.Id;// synch BPF - REMEMBER to use GUIDs for these
                            // 1264 - Ensure that we can execute the associated workflows on 'activation' on the very 1st step
                            if (entity.GetAttributeValue<int>("av_displayorder") == 1)
                            {
                                tracer.Trace("Create FIRST workflow step");
                                // First get parent template
                                var templateId = entity.GetAttributeValue<EntityReference>("av_workflowtemplateid").Id;
                                FilterExpression filterworkflowsOwnStep = new FilterExpression();
                                filterworkflowsOwnStep.AddCondition("av_workflowtemplateid", ConditionOperator.Equal, templateId);
                                //filterworkflowsOwnStep.AddCondition("statecode", ConditionOperator.Equal, 0);
                                filterworkflowsOwnStep.AddCondition("av_runonactivation", ConditionOperator.Equal, true);
                                List<Entity> nextStepExtensionList = FetchMultipleRecords("av_workflowstepextension", filterworkflowsOwnStep, new ColumnSet(new string[] { "av_workflowid" }), service);
                                if (nextStepExtensionList != null)
                                {
                                    tracer.Trace("Extensions to run on activation: {0}", nextStepExtensionList.Count);
                                }
                                foreach (var singleWorkflow in nextStepExtensionList)
                                {
                                    if (singleWorkflow.Contains("av_workflowid") && singleWorkflow["av_workflowid"] != null)
                                    {
                                        tracer.Trace("Processing workflow id : {0}", singleWorkflow.GetAttributeValue<EntityReference>("av_workflowid").Id);
                                        string targetEntityName = FetchWorkflowTarget(singleWorkflow.GetAttributeValue<EntityReference>("av_workflowid").Id, service);
                                        switch (targetEntityName)
                                        {
                                            case "av_submission":
                                                LaunchWorkflow(singleWorkflow.GetAttributeValue<EntityReference>("av_workflowid").Id.ToString(), entity.GetAttributeValue<EntityReference>("av_submissionid").Id.ToString(), service);
                                                tracer.Trace("ran for submission");
                                                break;
                                            case "av_workflowstep":
                                                LaunchWorkflow(singleWorkflow.GetAttributeValue<EntityReference>("av_workflowid").Id.ToString(), context.PrimaryEntityId.ToString(), service);
                                                tracer.Trace("ran for workflow step");
                                                break;
                                        }

                                    }
                                }
                                // 5695 - Set active process
                                Entity activeProcessUnique = new Entity();
                                string activeProcessName = "";
                                tracer.Trace("BPF Activation started: {0}", DateTime.UtcNow);

                                RetrieveProcessInstancesRequest bpfInstanceRequest = new RetrieveProcessInstancesRequest()
                                {
                                    EntityId = submissionReference.Id,
                                    EntityLogicalName = "av_submission"
                                };
                                RetrieveProcessInstancesResponse bpfInstanceResponse = (RetrieveProcessInstancesResponse)service.Execute(bpfInstanceRequest);
                                tracer.Trace("BPF Instances: {0}", bpfInstanceResponse.Processes.Entities.Count);
                                if (bpfInstanceResponse != null && bpfInstanceResponse.Processes != null && bpfInstanceResponse.Processes.Entities.Count > 0)
                                {
                                    tracer.Trace("BPF Instance found");
                                    Entity activeProcess = bpfInstanceResponse.Processes.Entities[0];
                                    activeProcessName = activeProcess.GetAttributeValue<string>("name");
                                    tracer.Trace(activeProcessName);
                                    FilterExpression filterActiveProcess = new FilterExpression();
                                    filterActiveProcess.AddCondition("name", ConditionOperator.Equal, activeProcessName);
                                    activeProcessUnique = FetchMultipleRecords("workflow", filterActiveProcess, new ColumnSet(new string[] { "uniquename" }), service).FirstOrDefault();
                                    if (activeProcessUnique != null && activeProcessUnique.Id != workflowId.Id)
                                    {
                                        tracer.Trace("Deleting {0}", activeProcess.Id);
                                        service.Delete(activeProcessUnique.GetAttributeValue<string>("uniquename"), activeProcess.Id);
                                    }

                                }

                                SetProcessRequest bpfRequest = new SetProcessRequest();
                                bpfRequest.Target = new EntityReference("av_submission", submissionReference.Id);
                                bpfRequest.NewProcess = new EntityReference("workflow", workflowId.Id);
                                tracer.Trace("About to run SetProcessRequest");
                                SetProcessResponse bpfResponse = (SetProcessResponse)service.Execute(bpfRequest);
                                foreach (var singleResult in bpfResponse.Results)
                                {
                                    tracer.Trace("{0}:{1}", singleResult.Key, singleResult.Value);
                                }


                                // end 5695
                            }
                            // end 1264
                        }
                        else
                        {
                            if (preimagePost.Contains("av_submissionid"))
                            {
                                submissionReference = preimagePost.GetAttributeValue<EntityReference>("av_submissionid");
                            }
                            // Calculate global deadline when display order = 1 or if any of the av_maximumduration change
                            if (preimagePost.GetAttributeValue<int>("av_displayorder") == 1)
                            {
                                Deadline newGlobalDeadline = CalculateGlobalDeadline(submissionReference.Id, service, entity.GetAttributeValue<DateTime>("av_datestarted"));
                                updatedsubmission["avtex_overalldeadline"] = newGlobalDeadline.date;
                                updatedsubmission["avtex_overallduration"] = newGlobalDeadline.duration;
                            }

                        }

                        updatedsubmission.Id = submissionReference.Id;
                        updatedsubmission["av_currentstepdeadline"] = newDeadline;
                        service.Update(updatedsubmission);
                        tracer.Trace("Submission updated from post create");
                    }
                    // In case that the individual duration of a workflow step changes
                    if (entity.Contains("av_maximumduration") &&
                        entity.GetAttributeValue<int>("av_maximumduration") > 0 &&
                        context.MessageName == "Update" &&
                        preimagePost.GetAttributeValue<DateTime>("av_datestarted") != null)
                    {
                        var relatedSubmission = preimagePost.GetAttributeValue<EntityReference>("av_submissionid").Id;
                        Entity updatedsubmission = new Entity("av_submission");
                        updatedsubmission.Id = relatedSubmission;
                        Deadline newGlobalDeadline = CalculateGlobalDeadline(relatedSubmission, service, preimagePost.GetAttributeValue<DateTime>("av_datestarted"));
                        updatedsubmission["avtex_overalldeadline"] = newGlobalDeadline.date;
                        updatedsubmission["avtex_overallduration"] = newGlobalDeadline.duration;
                        service.Update(updatedsubmission);
                    }
                }

            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }

        private Deadline CalculateGlobalDeadline(Guid submissionId, IOrganizationService service, DateTime startingDate)
        {
            FilterExpression filterSteps = new FilterExpression();
            filterSteps.AddCondition("av_submissionid", ConditionOperator.Equal, submissionId);
            filterSteps.AddCondition("statecode", ConditionOperator.Equal, 0);
            var steps = FetchMultipleRecords("av_workflowstep", filterSteps, new ColumnSet(new string[] { "av_maximumduration" }), service);
            var totalDuration = 0;
            foreach (var singleStep in steps)
            {
                totalDuration += singleStep.GetAttributeValue<int>("av_maximumduration");
            }

            Deadline newDeadline = new Deadline();
            newDeadline.date = AddBusinessDays(startingDate, totalDuration, service);
            newDeadline.duration = totalDuration;

            //
            return newDeadline;
        }

        private bool VerifyRequiredQuestionsAnswered(IPluginExecutionContext context, ITracingService tracer, IOrganizationService service)
        {
            bool allAnswered = true;
            // Get associated questions that are required
            FilterExpression filterQuestions = new FilterExpression();
            //filterQuestions.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterQuestions.AddCondition("av_workflowstepid", ConditionOperator.Equal, context.PrimaryEntityId);
            filterQuestions.AddCondition("av_isrequired", ConditionOperator.Equal, true);
            var questionList = FetchMultipleRecords("av_question", filterQuestions, new ColumnSet(new string[] { "av_response", "av_responsedatatype", "av_numericrange", "av_plainnumber", "av_text", "av_dateresponse", "av_currencyresponse", "av_triplebooleanresponse", "av_acceptabilityresponse" }), service);
            if (questionList != null)
            {
                // HINT: Response data types: Default, Currency, Date, Numeric Range, Plain Number, Text, Tribool, Acceptability
                // Loop thru all and see if all have answers
                foreach (var singleQuestion in questionList)
                {
                    var responseType = GetOptionSetValueLabel("av_question", "av_responsedatatype", singleQuestion.GetAttributeValue<OptionSetValue>("av_responsedatatype").Value, service);
                    tracer.Trace("Checking questions: {0} for type: {1} QuestionId: {2}", DateTime.Now.ToLongDateString(), responseType, singleQuestion.Id.ToString());
                    switch (responseType)
                    {
                        case "Boolean":
                            if (!singleQuestion.Contains("av_response"))
                            {
                                allAnswered = false;
                            }
                            break;
                        case "Currency":
                            if (!singleQuestion.Contains("av_currencyresponse"))
                            {
                                allAnswered = false;
                            }
                            else
                            {
                                if (singleQuestion.GetAttributeValue<Money>("av_currencyresponse").Value == 0)
                                {
                                    allAnswered = false;
                                }
                            }
                            break;
                        case "Date":
                            if (!singleQuestion.Contains("av_dateresponse"))
                            {
                                allAnswered = false;
                            }
                            break;
                        case "Numeric Range":
                            if (!singleQuestion.Contains("av_numericrange"))
                            {
                                allAnswered = false;
                            }
                            else
                            {
                                if (singleQuestion.GetAttributeValue<int>("av_numericrange") == 0)
                                {
                                    allAnswered = false;
                                }
                            }
                            break;
                        case "Plain Number":
                            if (!singleQuestion.Contains("av_plainnumber"))
                            {
                                allAnswered = false;
                            }
                            else
                            {
                                if (singleQuestion.GetAttributeValue<int>("av_plainnumber") == 0)
                                {
                                    allAnswered = false;
                                }
                            }
                            break;
                        case "Text":
                            if (!singleQuestion.Contains("av_text"))
                            {
                                allAnswered = false;
                            }
                            else
                            {
                                if (singleQuestion.GetAttributeValue<string>("av_text") == "")
                                {
                                    allAnswered = false;
                                }
                            }
                            break;
                        case "Triple Boolean":
                            if (!singleQuestion.Contains("av_triplebooleanresponse"))
                            {
                                allAnswered = false;
                            }
                            break;
                        case "Acceptability":
                            if (!singleQuestion.Contains("av_acceptabilityresponse"))
                            {
                                allAnswered = false;
                            }
                            break;
                    }
                    if (!allAnswered)
                    {
                        break;
                    }
                }
                tracer.Trace("Done checking questions");
            }
            return allAnswered;
        }

        private void MoveToNextStep(ITracingService tracer, IOrganizationService service, Entity preimage, int nextStep)
        {
            ExecuteTransactionRequest transactionRequest = new ExecuteTransactionRequest()
            {
                Requests = new OrganizationRequestCollection(),
                ReturnResponses = true
            };
            var parentSubmission = preimage.GetAttributeValue<EntityReference>("av_submissionid");
            FilterExpression filtersubmission = new FilterExpression();
            filtersubmission.AddCondition("statecode", ConditionOperator.Equal, 0); // active
            if (nextStep != -1) // 11/11/19
            {
                filtersubmission.AddCondition("av_displayorder", ConditionOperator.Equal, nextStep);
            }
            else
            {
                filtersubmission.AddCondition("av_displayorder", ConditionOperator.Equal, preimage.GetAttributeValue<int>("av_previousstep"));
            }
            filtersubmission.AddCondition("av_submissionid", ConditionOperator.Equal, parentSubmission.Id);
            tracer.Trace("Filter Ready");
            var nextStepRecord = FetchMultipleRecords("av_workflowstep", filtersubmission, new ColumnSet(new string[] { "av_workflowid", "av_processstageid", "av_workflowtemplateid" }), service).FirstOrDefault();
            Entity changedWorkflowStep = new Entity("av_workflowstep");
            if (nextStepRecord != null)
            {
                tracer.Trace("Next step found");
                //var newIscompletedStatus = GetOptionSetValueValue("av_workflowstep", "av_iscompleted", "Currently Active", service);
                // store next step's start date
                changedWorkflowStep.Id = nextStepRecord.Id;
                changedWorkflowStep["av_datestarted"] = DateTime.UtcNow;
                changedWorkflowStep["av_currentlyactive"] = true;
                changedWorkflowStep["av_iscompleted"] = null; // 11/01/19
                changedWorkflowStep["av_previousstep"] = preimage.GetAttributeValue<int>("av_displayorder");// 11/11/19 To enable dynamic return IF 'nextstep' == -1
                UpdateRequest stepUpdateRequest = new UpdateRequest();
                tracer.Trace("stepUpdateRequest initialized");
                stepUpdateRequest.Target = changedWorkflowStep;
                // This is correct but needs to be outside a transaction so that context.Depth can be used to determine if edit is launched from the form or the plugin
                // transactionRequest.Requests.Add(stepUpdateRequest);
                service.Execute(stepUpdateRequest);
                tracer.Trace("stepUpdateRequest executed");
                //// Update parent submission ownerid (Note: We can't use the actual owner of the step since it could've changed to a user, in case we return to a step previously worked on)
                //var parentTemplate = service.Retrieve("av_workflowtemplate", nextStepRecord.GetAttributeValue<EntityReference>("av_workflowtemplateid").Id, new ColumnSet(new string[] { "ownerid" }));
                //Entity updatedSubmission = new Entity("av_submission");
                //updatedSubmission.Id = parentSubmission.Id;
                //updatedSubmission["ownerid"] = new EntityReference() { Id = parentTemplate.GetAttributeValue<EntityReference>("ownerid").Id, LogicalName = parentTemplate.GetAttributeValue<EntityReference>("ownerid").LogicalName };
                //UpdateRequest submissionUpdateRequest = new UpdateRequest();
                //submissionUpdateRequest.Target = updatedSubmission;
                //transactionRequest.Requests.Add(submissionUpdateRequest);
                //// end update submission

                // Execute workflows for next step if available
                // On Activation for Next Step
                FilterExpression filterworkflowsOwnStep = new FilterExpression();
                filterworkflowsOwnStep.AddCondition("av_workflowstepid", ConditionOperator.Equal, nextStepRecord.Id);
                //filterworkflowsOwnStep.AddCondition("statecode", ConditionOperator.Equal, 0);
                filterworkflowsOwnStep.AddCondition("av_runonactivation", ConditionOperator.Equal, true);
                var nextStepExtensionList = FetchMultipleRecords("av_workflowstepextension", filterworkflowsOwnStep, new ColumnSet(new string[] { "av_workflowid" }), service);
                tracer.Trace("nextStepExtensionList fetched");
                foreach (var singleWorkflow in nextStepExtensionList)
                {
                    if (singleWorkflow.Contains("av_workflowid"))
                    {
                        string targetEntityName = FetchWorkflowTarget(singleWorkflow.GetAttributeValue<EntityReference>("av_workflowid").Id, service);
                        switch (targetEntityName)
                        {
                            case "av_submission":
                                tracer.Trace("Activation Submission, added to request");
                                transactionRequest.Requests.Add(LaunchWorkflow(singleWorkflow.GetAttributeValue<EntityReference>("av_workflowid").Id.ToString(), preimage.GetAttributeValue<EntityReference>("av_submissionid").Id.ToString(), false, service));
                                break;
                            case "av_workflowstep":
                                tracer.Trace("Activation workflowstep, added to request");
                                transactionRequest.Requests.Add(LaunchWorkflow(singleWorkflow.GetAttributeValue<EntityReference>("av_workflowid").Id.ToString(), nextStepRecord.Id.ToString(), false, service));
                                break;
                            default:
                                tracer.Trace("Crash & Burn: {0}", targetEntityName);
                                break;
                        }

                    }
                }
            }
            // update BPF if needed
            tracer.Trace("parent submission id - {0}", preimage.GetAttributeValue<EntityReference>("av_submissionid").Id);
            Entity parentCase = service.Retrieve("av_submission", preimage.GetAttributeValue<EntityReference>("av_submissionid").Id, new ColumnSet(new string[] { "processid", "stageid" }));
            tracer.Trace("parentCase fetched");
            Entity changedsubmission = new Entity("av_submission");
            //  
            RetrieveProcessInstancesRequest submissionBpfInstanceRequest = new RetrieveProcessInstancesRequest()
            {
                EntityId = preimage.GetAttributeValue<EntityReference>("av_submissionid").Id,
                EntityLogicalName = "av_submission"
            };
            RetrieveProcessInstancesResponse submissionBpfInstanceResponse = (RetrieveProcessInstancesResponse)service.Execute(submissionBpfInstanceRequest);
            tracer.Trace("submissionBpfInstanceResponse count {0}", submissionBpfInstanceResponse.Processes.Entities.Count);
            if (submissionBpfInstanceResponse.Processes.Entities.Count > 0 && nextStepRecord != null && nextStepRecord.Contains("av_workflowid") && nextStepRecord["av_workflowid"] != null)
            {
                int activeBpfIndex = 0;
                foreach (var activeBpf in submissionBpfInstanceResponse.Processes.Entities)
                {
                    tracer.Trace("Comparing {0}, {1}", activeBpf.GetAttributeValue<EntityReference>("processid").Id, nextStepRecord.GetAttributeValue<EntityReference>("av_workflowid").Id);
                    if (activeBpf.GetAttributeValue<EntityReference>("processid").Id == nextStepRecord.GetAttributeValue<EntityReference>("av_workflowid").Id)
                    {
                        break;
                    }
                    activeBpfIndex++;
                }
                tracer.Trace("BPF Index to use: {0}", activeBpfIndex);
                var instanceId = submissionBpfInstanceResponse.Processes.Entities[activeBpfIndex].Id; // active process
                tracer.Trace("BPF ID : {0}", instanceId.ToString());
                // 1815 Since we have multiple BPFs, need to retrieve name dynamically
                tracer.Trace("Fetching workflow with id {0}", nextStepRecord.GetAttributeValue<EntityReference>("av_workflowid").Id);
                var bpfName = submissionBpfInstanceResponse.Processes.Entities[activeBpfIndex].GetAttributeValue<string>("name");
                FilterExpression filterActiveBpf = new FilterExpression();
                filterActiveBpf.AddCondition("name", ConditionOperator.Equal, bpfName);
                var associatedProcess = FetchMultipleRecords("workflow", filterActiveBpf, new ColumnSet(new string[] { "uniquename" }), service).FirstOrDefault();
                //Entity associatedProcess = service.Retrieve("workflow", submissionBpfInstanceResponse.Processes.Entities[0].Id, new ColumnSet(new string[] { "uniquename" }));
                var instanceLogicalName = associatedProcess.GetAttributeValue<string>("uniquename");
                tracer.Trace("BPF Instance entity name: {0}", instanceLogicalName);
                //
                var currentStageId = submissionBpfInstanceResponse.Processes.Entities[activeBpfIndex].GetAttributeValue<Guid>("processstageid");
                //
                if (nextStepRecord != null && currentStageId != nextStepRecord.GetAttributeValue<EntityReference>("av_processstageid").Id)
                {
                    tracer.Trace("New stage found - Need to advance BPF");

                    Entity updatedBPF = service.Retrieve(instanceLogicalName, instanceId, new ColumnSet(new string[] { "activestageid" }));
                    var stageLogicalName = updatedBPF.GetAttributeValue<EntityReference>("activestageid").LogicalName;
                    tracer.Trace("Stage entity: {0}", stageLogicalName);
                    updatedBPF["activestageid"] = new EntityReference() { LogicalName = stageLogicalName, Id = nextStepRecord.GetAttributeValue<EntityReference>("av_processstageid").Id };
                    UpdateRequest parentBPFRequest = new UpdateRequest();
                    parentBPFRequest.Target = updatedBPF;
                    transactionRequest.Requests.Add(parentBPFRequest);

                }
            }
            else
            {
                tracer.Trace("BPF Not Enabled for this record.");
            }
            // run extended workflows if any
            // Execute all requests in a transaction
            // On Completion for Current Step
            FilterExpression filterworkflowsNextStep = new FilterExpression();
            filterworkflowsNextStep.AddCondition("av_workflowstepid", ConditionOperator.Equal, preimage.Id);
            //filterworkflowsNextStep.AddCondition("statecode", ConditionOperator.Equal, 0);
            filterworkflowsNextStep.AddCondition("av_runoncompletion", ConditionOperator.Equal, true);
            var extensionList = FetchMultipleRecords("av_workflowstepextension", filterworkflowsNextStep, new ColumnSet(new string[] { "av_workflowid" }), service);
            foreach (var singleWorkflow in extensionList)
            {
                if (singleWorkflow.Contains("av_workflowid"))
                {
                    string targetEntityName = FetchWorkflowTarget(singleWorkflow.GetAttributeValue<EntityReference>("av_workflowid").Id, service);
                    switch (targetEntityName)
                    {
                        case "av_submission":
                            tracer.Trace("Completion Submission, added to request");
                            transactionRequest.Requests.Add(LaunchWorkflow(singleWorkflow.GetAttributeValue<EntityReference>("av_workflowid").Id.ToString(), preimage.GetAttributeValue<EntityReference>("av_submissionid").Id.ToString(), false, service));
                            break;
                        case "av_workflowstep":
                            tracer.Trace("Completion Workflowstep, added to request");
                            transactionRequest.Requests.Add(LaunchWorkflow(singleWorkflow.GetAttributeValue<EntityReference>("av_workflowid").Id.ToString(), preimage.Id.ToString(), false, service));
                            break;
                        default:
                            tracer.Trace("Crash & Burn: {0}", targetEntityName);
                            break;
                    }

                }
            }
            //
            ExecuteTransactionResponse transactionResponse = (ExecuteTransactionResponse)service.Execute(transactionRequest);
            tracer.Trace("Done with updates");
        }

        private string FetchWorkflowTarget(Guid id, IOrganizationService service)
        {
            string workflowTarget = "";
            var workflowRecord = service.Retrieve("workflow", id, new ColumnSet(new string[] { "primaryentity" }));
            if (workflowRecord != null && workflowRecord.Id != Guid.Empty)
            {
                if (workflowRecord.Contains("primaryentity"))
                {
                    workflowTarget = workflowRecord.GetAttributeValue<string>("primaryentity");
                }
            }
            return workflowTarget;
        }


        #region Helpers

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

        private int CalculateBusinessDays(DateTime startDate, DateTime endDate, IOrganizationService crmService)
        {
            List<DateTime> holidays = LoadHolidays(crmService);
            DateTime processedDate = startDate;
            DateTime endProcessDate = endDate;
            int days = endProcessDate.Subtract(processedDate).Days;
            int businessDays = 0;
            if (days != 0)
            {
                int direction = days < 0 ? -1 : 1;
                while (days != 0)
                {
                    processedDate = processedDate.AddDays(direction);
                    if (processedDate.DayOfWeek != DayOfWeek.Saturday && processedDate.DayOfWeek != DayOfWeek.Sunday && !IsHoliday(processedDate, holidays))
                    {
                        days -= direction;
                        businessDays++;
                    }
                }
                businessDays = businessDays * direction;
            }
            return businessDays;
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

        public static int GetOptionSetValueValue(string entityName, string attributeName, string optionsetvaluelabel, IOrganizationService crmService)
        {
            int fetchedValue = 0;
            RetrieveAttributeRequest attributeRequest = new RetrieveAttributeRequest()
            {
                EntityLogicalName = entityName,
                LogicalName = attributeName,
                RetrieveAsIfPublished = true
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

        public void LaunchWorkflow(string workflowId, string entityId, IOrganizationService crmService)
        {
            ExecuteWorkflowRequest workflowRequest = new ExecuteWorkflowRequest();
            workflowRequest.WorkflowId = new Guid(workflowId);
            workflowRequest.EntityId = new Guid(entityId);
            ExecuteWorkflowResponse workflowResponse = (ExecuteWorkflowResponse)crmService.Execute(workflowRequest);
        }

        public ExecuteWorkflowRequest LaunchWorkflow(string workflowId, string entityId, bool runImmediately, IOrganizationService crmService)
        {
            ExecuteWorkflowRequest workflowRequest = new ExecuteWorkflowRequest();
            if (!runImmediately)
            {
                workflowRequest.WorkflowId = new Guid(workflowId);
                workflowRequest.EntityId = new Guid(entityId);
            }
            else
            {
                LaunchWorkflow(workflowId, entityId, crmService);
            }
            return workflowRequest;
        }

        // 7494
        public EntityReference FetchWorkflowTemplate(Guid submissionId, string description, IOrganizationService service)
        {
            EntityReference workflowTemplate = new EntityReference();
            Entity submissionType = service.Retrieve("av_submission", submissionId, new ColumnSet(new string[] { "av_submissiontypeid" }));
            FilterExpression filterWorkflowTemplate = new FilterExpression();
            filterWorkflowTemplate.AddCondition("av_name", ConditionOperator.Equal, description);
            filterWorkflowTemplate.AddCondition("av_submissiontypeid", ConditionOperator.Equal, submissionType.GetAttributeValue<EntityReference>("av_submissiontypeid").Id);
            var fetchedTemplate = FetchMultipleRecords("av_workflowtemplate", filterWorkflowTemplate, new ColumnSet(false), service).FirstOrDefault();
            if (fetchedTemplate != null)
            {
                workflowTemplate = new EntityReference() { LogicalName = "av_workflowtemplate", Id = fetchedTemplate.Id };
            }
            return workflowTemplate;
        }

        public enum PluginStages
        {
            PreValidation = 10,
            PreOperation = 20,
            MainOperation = 30,
            PostOperation = 40
        }

        public class Deadline
        {
            public int duration { get; set; }
            public DateTime date { get; set; }
        }

        #endregion


    }
}