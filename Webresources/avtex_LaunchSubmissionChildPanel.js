// 9.0 conversion
var parentXrmPage = null;
var parentXrmPageContext = null;
var userId = null;
var entityName = "";
var entityId = "";
// For  Metadata optionsets
var workflowResponses = [];
var booleanResponses = [];
var tribooleanResponses = [];
var acceptabilityResponses = [];
var negotiationResponses = []; //080521
// For tracking operations
var operationTracker = [];// format= entityName, entityId
// Optional filter for dispositions
var optionalFilterArray = [];

function LaunchSubmissionChildPanel(formContext, currentId) {
    LoadFormContext(formContext);

    entityId = removeCurlyBrackets(currentId);
    userId = removeCurlyBrackets(userId);
    var parameters = entityId;
    if (checkCOIStatus(entityId)) {
        //
        Xrm.Navigation.navigateTo(
            { pageType: "webresource", webresourceName: "avtex_SubmissionChildPanel.html", data: parameters },
            { target: 2, position: 2, width: { value: 30, unit: "%" } }
        ).then(onSuccessfulCreation);
    }
}

function onSuccessfulCreation(result) {
    parentXrmPage.data.refresh();
}

function hideBpf(formContext) {
    LoadFormContext(formContext);
    parentXrmPage.ui.process.setVisible(false);
}

function populatePanel() {
    debugger;
    LoadFormContext();
    // Get options WorkflowStep
    workflowResponses = FetchOptionsetFromMetadata("av_workflowstep", "av_iscompleted");
    // Get options Question
    booleanResponses = FetchGlobalOptionsetFromMetadata("av_question", "av_response");
    tribooleanResponses = FetchGlobalOptionsetFromMetadata("av_question", "av_triplebooleanresponse");
    acceptabilityResponses = FetchGlobalOptionsetFromMetadata("av_question", "av_acceptabilityresponse");
    negotiationResponses = FetchGlobalOptionsetFromMetadata("av_question", "avtex_negotiationresponse");
    //
    entityName = "av_submission";
    entityId = getParameter();
    // get all workflow steps for this submission
    var workflowSteps = FetchRecordsWithFilter("av_workflowstep", "filter=_av_submissionid_value eq '" + entityId + "'&$orderby=av_displayorder", 
        ["av_workflowstepid", "av_iscompleted", "av_name", "av_currentlyactive", "av_datestarted", "av_deadline", "_avtex_dispositionoptionalfilter_value"]);
    for (var i = 0; i < workflowSteps.length; i++) {
        var optionalFilter = {};
        optionalFilter["dispositionId"] = workflowSteps[i]["av_workflowstepid"];
        optionalFilter["optionalFilter"] = workflowSteps[i]["_avtex_dispositionoptionalfilter_value"];
        optionalFilterArray.push(optionalFilter);
        //
        var iconInfo = GetIcon(workflowSteps[i]["av_currentlyactive"], workflowSteps[i]["av_iscompleted@OData.Community.Display.V1.FormattedValue"], workflowSteps[i]["av_datestarted"], workflowSteps[i]["av_deadline"]);
        AddDisposition(workflowSteps[i]["av_currentlyactive"], workflowSteps[i]["av_name"], workflowSteps[i]["av_iscompleted@OData.Community.Display.V1.FormattedValue"], iconInfo, workflowSteps[i]["av_workflowstepid"]);
        var questionList = FetchRecordsWithFilter("av_question",
            "filter=_av_workflowstepid_value eq '" + workflowSteps[i]["av_workflowstepid"] + "' &$orderby=av_displayorder",
            ["av_body", "av_acceptabilityresponse", "avtex_negotiationresponse", "av_currencyresponse", "av_dateresponse", "av_datetimeresponse", "av_isrequired", "av_numericrange",
            "av_plainnumber", "av_rangemaximum", "av_rangeminimum", "av_response", "av_responsedatatype", "av_summary", "av_text", "av_triplebooleanresponse",
            "av_questionid"]);
        for (var j = 0; j < questionList.length; j++) {
            AddQuestion(questionList[j], workflowSteps[i]["av_iscompleted"]);
        }
    }
    var loader = document.getElementById("loader");
    if (loader != null) {
        loader.style = "display:none;";
    }


}

function createDropdown(metadataArray, response, isDisabled) {
    var newSelect = document.createElement("select");
    var emptyOption = document.createElement("option");
    emptyOption.innerHTML = "---";
    emptyOption.value = 0;
    newSelect.appendChild(emptyOption);
    //
    for (var i = 0; i < metadataArray.length; i++) {
        var newOption = document.createElement("option");
        newOption.innerHTML = metadataArray[i].Label.LocalizedLabels[0].Label;
        newOption.value = metadataArray[i].Value;
        if (response != "" && response == metadataArray[i].Label.LocalizedLabels[0].Label) {
            newOption.selected = "selected";
        }
        newSelect.appendChild(newOption);
    }
    if (isDisabled) {
        newSelect.disabled = "disabled";
    }
    return newSelect;
}

async function savePanel() {
    // Save routine
    LoadFormContext();
    debugger;
    var loadMessage = document.getElementById("loadMessage");
    if (loadMessage != null) {
        loadMessage.innerHTML = "Saving ...";
    }
    var loader = document.getElementById("loader");
    if (loader != null) {
        loader.style = "display:block;";
    }
    var globalPanel = document.getElementById("globalPanel");
    if (globalPanel != null) {
        globalPanel.style = "display:none;";
    }
    //
    await ActualSave();
    return new Promise(function(resolve, reject){
        console.log("Done saving");
    });
   
}

async function ActualSave(){
    return new Promise(function(resolve, reject) {
        var attributeType = "";
        var fieldName = "";
        var fieldValue;
        // Save Questions
        for (var i = 0; i < operationTracker.length; i++) {
            var changedControl = document.getElementById(operationTracker[i][1]);
            if (changedControl != null && operationTracker[i][0] == "av_question") {
                if (changedControl.nodeName == "INPUT") {
                    // find type of control if INPUT
                    for (var j = 0; j < changedControl.attributes.length; j++) {
                        if (changedControl.attributes[j].nodeName == "type") {
                            attributeType = changedControl.attributes[j].nodeValue;
                        }
                        if (changedControl.attributes[j].nodeName == "data-fieldname") {
                            fieldName = changedControl.attributes[j].nodeValue;
                        }
                    }
                    switch (attributeType) {
                        case "date":

                            var year = Number(changedControl.value.substr(0, 4));
                            var month = Number(changedControl.value.substr(5, 2))-1;
                            var day = Number(changedControl.value.substr(8, 2));
                            var offset = new Date(changedControl.value).getTimezoneOffset() / 60;
                            fieldValue = new Date(Date.UTC(year, month, day, offset, 0, 0));
                            break;
                        case "number":
                            fieldValue = Number(changedControl.value);
                            break;
                        case "text":
                            fieldValue = changedControl.value;
                            break;
                    }
                } else if (changedControl.nodeName == "SELECT") {
                    var optionsetObject = {};
                    optionsetObject["value"] = Number(changedControl.value);
                    // find field name
                    for (var j = 0; j < changedControl.attributes.length; j++) {
                        if (changedControl.attributes[j].nodeName == "data-fieldname") {
                            fieldName = changedControl.attributes[j].nodeValue;
                            break;
                        }
                    }
                    //
                    fieldValue = changedControl.value;
                }
                //
                //Actual Update
                UpdateRecordById("av_question", operationTracker[i][1], fieldName, fieldValue);

            }
        }
        // Save Dispositions
        for (var i = 0; i < operationTracker.length; i++) {
            var changedControl = document.getElementById(operationTracker[i][1]);
            if (changedControl != null && operationTracker[i][0] == "av_workflowstep") {
                for (var j = 0; j < changedControl.attributes.length; j++) {
                    if (changedControl.attributes[j].nodeName == "data-fieldname") {
                        fieldName = changedControl.attributes[j].nodeValue;
                        break;
                    }
                }
                fieldValue = Number(changedControl.value);
                var missingRequiredQuestion = VerifyRequiredQuestionsAnswered(operationTracker[i][1]);
                var optionalFilterQuestion = CheckOptionalFilter(operationTracker[i][1], entityId);
                if (missingRequiredQuestion == "" && optionalFilterQuestion == "") {
                    var confirmSave = confirm("Select OK to confirm this Disposition Response.");// requested dialog before disposition save
                    if (confirmSave) {
                        UpdateRecordById("av_workflowstep", operationTracker[i][1], fieldName, fieldValue);
                    }
                } else {
                    //compose alert message
                    var compositeMessage = missingRequiredQuestion + " " + optionalFilterQuestion;
                    var alertStrings = { text: compositeMessage, title: "Error" };
                    var alertOptions = { height: 120, width: 260 };
                    parent.Xrm.Navigation.openAlertDialog(alertStrings, alertOptions).then(
                        function (success) {
                            console.log("Alert dialog closed");
                        },
                        function (error) {
                            console.log(error.message);
                        }
                    );
                }
            }
        }
        //
        window.close();
    });
}

function AddDisposition(isActive, name, response, iconInfo, dispositionId) {
    var bodyContent = document.getElementById("SubmissionChildPanel");
    if (bodyContent) {
        var newRow = document.createElement("tr");
        var newColumnIcon = document.createElement("td");
        var iconContent = document.createElement("img");
        var newColumnName = document.createElement("td");
        var nameContent = document.createElement("div");
        var newColumnResponse = document.createElement("td");
        if (typeof response == "undefined") {
            response = "";
        }
        var responseContent = createDropdown(workflowResponses, response, !isActive);

        iconContent.src = iconInfo[0];
        iconContent.title = iconInfo[1];
        newColumnIcon.appendChild(iconContent);
        nameContent.innerHTML = name;
        nameContent.style = "width: 220px;font-weight: bold;white-space: nowrap;overflow: hidden;text-overflow: ellipsis;";
        newColumnName.title = name;
        newColumnName.appendChild(nameContent);
        responseContent.id = dispositionId;
        responseContent.setAttribute("data-fieldname", "av_iscompleted");
        responseContent.onchange = function () {operationTracker.push(["av_workflowstep", dispositionId]) };
        newColumnResponse.appendChild(responseContent);


        newRow.appendChild(newColumnIcon);
        newRow.appendChild(newColumnName);
        newRow.appendChild(newColumnResponse);

        bodyContent.appendChild(newRow);
    }
}

function AddQuestion(questionRecord, workflowStepResponse) {
    var isDisabled = true;
    if (typeof workflowStepResponse == "undefined" || workflowStepResponse == null || workflowStepResponse == 0) {
        isDisabled = false;
    }

    // Select content based on av_responsedatatype
    var questionType = questionRecord["av_responsedatatype@OData.Community.Display.V1.FormattedValue"];
    var responseContent;
    var response;
    switch (questionType) {
        case "Boolean":
            if (typeof questionRecord["av_response@OData.Community.Display.V1.FormattedValue"] == "undefined") {
                response = "";
            } else {
                response = questionRecord["av_response@OData.Community.Display.V1.FormattedValue"];
            }
            responseContent = createDropdown(booleanResponses, response, isDisabled);
            responseContent.setAttribute("data-fieldname", "av_response");
            break;
        case "Numeric Range":
            responseContent = document.createElement("input");
            responseContent.type = "number";
            responseContent.min = questionRecord["av_rangeminimum"];
            responseContent.max = questionRecord["av_rangemaximum"];
            responseContent.value = questionRecord["av_numericrange"];
            responseContent.setAttribute("data-fieldname", "av_numericrange");
            break;
        case "Plain Number":
            responseContent = document.createElement("input");
            responseContent.type = "number";
            responseContent.value = questionRecord["av_plainnumber"];
            responseContent.setAttribute("data-fieldname", "av_plainnumber");
            break;
        case "Text":
            responseContent = document.createElement("input");
            responseContent.type = "text";
            responseContent.value = questionRecord["av_text"];
            responseContent.setAttribute("data-fieldname", "av_text");
            break;
        case "Datetime":
            responseContent = document.createElement("input");
            responseContent.type = "datetime-local";
            responseContent.value = questionRecord["av_datetimeresponse"];
            responseContent.setAttribute("data-fieldname", "av_datetimeresponse");
            break;
        case "Date":
            var passedDate = new Date(questionRecord["av_dateresponse"]);
            responseContent = document.createElement("input");
            responseContent.type = "date";
            if (questionRecord["av_dateresponse"] != null) {
                responseContent.value = passedDate.getFullYear().toString() + "-" + (passedDate.getMonth() + 1).toString().padStart(2, '0') + "-" + passedDate.getDate().toString().padStart(2, '0');
            }
            responseContent.setAttribute("data-fieldname", "av_dateresponse");
            break;
        case "Currency":
            responseContent = document.createElement("input");
            responseContent.type = "number";
            responseContent.step = "0.01";
            responseContent.value = questionRecord["av_currencyresponse"];
            responseContent.setAttribute("data-fieldname", "av_currencyresponse");
            break;
        case "Triple Boolean":
            if (typeof questionRecord["av_triplebooleanresponse@OData.Community.Display.V1.FormattedValue"] == "undefined") {
                response = "";
            } else {
                response = questionRecord["av_triplebooleanresponse@OData.Community.Display.V1.FormattedValue"];
            }
            responseContent = createDropdown(tribooleanResponses, response, isDisabled);
            responseContent.setAttribute("data-fieldname", "av_triplebooleanresponse");
            break;
        case "Acceptability":
            if (typeof questionRecord["av_acceptabilityresponse@OData.Community.Display.V1.FormattedValue"] == "undefined") {
                response = "";
            } else {
                response = questionRecord["av_acceptabilityresponse@OData.Community.Display.V1.FormattedValue"];
            }
            responseContent = createDropdown(acceptabilityResponses, response, isDisabled);
            responseContent.setAttribute("data-fieldname", "av_acceptabilityresponse");
            break;
        case "Negotiation":
            // 080521
            if (typeof questionRecord["avtex_negotiationresponse@OData.Community.Display.V1.FormattedValue"] == "undefined") {
                response = "";
            } else {
                response = questionRecord["avtex_negotiationresponse@OData.Community.Display.V1.FormattedValue"];
            }
            responseContent = createDropdown(negotiationResponses, response, isDisabled);
            responseContent.setAttribute("data-fieldname", "avtex_negotiationresponse");
            break;
    }

    //
    var bodyContent = document.getElementById("SubmissionChildPanel");
    if (bodyContent) {
        var newRow = document.createElement("tr");
        var newColumnIcon = document.createElement("td");
        var newColumnName = document.createElement("td");
        var nameContent = document.createElement("div");
        var newColumnResponse = document.createElement("td");

        newColumnIcon.innerHTML = "";
        var requiredPrefix = "";
        if (questionRecord["av_isrequired"]) {
            requiredPrefix = "* ";
        }


        nameContent.innerHTML = requiredPrefix + questionRecord["av_summary"];
        nameContent.style = "padding-left:20px;width: 200px;white-space: nowrap;overflow: hidden;text-overflow: ellipsis;";
        newColumnName.title = questionRecord["av_body"];
        newColumnName.appendChild(nameContent);
        responseContent.id = questionRecord["av_questionid"];
        responseContent.onchange = function () { operationTracker.push(["av_question", questionRecord["av_questionid"]]) };
        if (isDisabled) {
            responseContent.disabled = "disabled";
        }
        newColumnResponse.appendChild(responseContent);

        newRow.appendChild(newColumnIcon);
        newRow.appendChild(newColumnName);
        newRow.appendChild(newColumnResponse);

        bodyContent.appendChild(newRow);
    }
}

function GetIcon(isActive, isCompleted, dateStarted, deadline) {
    var completeStatus = isCompleted;
    if (isActive) {
        completeStatus = "Currently Active";
    }
    var started = Date.parse(dateStarted);
    var icon = "av_inprogress.ico"; // yellow
    var tooltip = "Not started";
    switch (completeStatus) {

        case "Acceptable":
        case "Yes":
            icon = "av_complete.ico"; // green
            tooltip = "Acceptable";
            break;
        case "Currently Active":
            if (started != null && deadline != null && Date.now() > Date.parse(deadline)) {
                icon = "av_overdue.ico";
                tooltip = "Overdue";
            }
            if (started != null && deadline != null && Date.now() <= Date.parse(deadline)) {
                icon = "av_underconstruction.png";
                tooltip = "In Progress";
            }
            break;
        case "Unacceptable":
        case "No":
            icon = "av_overdue.ico";
            tooltip = "Unacceptable";
            break;
    }

    var selectedIcon = [icon, tooltip];
    return selectedIcon;
}

function getParameter() {
    var parameter = "";
    var vals = new Array();
    if (location.search != "") {
        vals = location.search.substr(1).split("&");
        for (var i in vals) {
            vals[i] = vals[i].replace(/\+/g, " ").split("=");
        }
        //look for the parameter named 'data'  

        for (var i in vals) {
            if (vals[i][0].toLowerCase() == "data") {
                //parameter = parseParameter(vals[i][1]);
                parameter = decodeURIComponent(vals[i][1]);

                break;
            }
        }
    }
    return parameter;
}

function checkCOIStatus(submissionId) {
    var errorMessage = "";
    var isAllowed = false;
    if (submissionId != null) {
        // 1624 Find if user is exempted plus US 2356
        var isExempted = CheckIfExcluded(userId.toLowerCase(), submissionId) || VerifyMembershipContractingGroupTeam();
        if (!isExempted) {
            //
            var coiRecord = FetchRecordsWithFilter("av_coiassessment", "filter=_av_submissionid_value eq '" + submissionId + "' and _av_userid_value eq '" + userId + "' and statecode eq 0", ["avtex_overallstatus", "av_status"]);
            if (coiRecord.length == 0) {
                isAllowed = false;
                errorMessage = "User does not have a Conflict of Interest assessment record";
            } else {
                // use overall status
                var overallStatus = coiRecord[0]["avtex_overallstatus@OData.Community.Display.V1.FormattedValue"];
                if (overallStatus != "No Conflict" && overallStatus != "Override Conflict") {
                    isAllowed = false;
                    errorMessage = "Conflict of Interest has not been verified";
                }
                else {
                    isAllowed = true;
                }
            }
            //
            if (isAllowed) {
                parentXrmPage.ui.clearFormNotification("noCOI");
            } else {
                parentXrmPage.ui.setFormNotification(errorMessage, "INFO", "noCOI");
            }
        } else {
            isAllowed = true;
        }
    }
    return isAllowed;
}

function CheckIfExcluded(userId, submissionId) {
    var submissionRecord = FetchRecordsWithFilter("av_submission",
        "filter=av_submissionid eq '" + submissionId + "'",
        ["_avtex_contractingbranchchiefuserid_value", "_avtex_programbranchchiefuserid_value", "_avtex_contractingofficeruserid_value", "_avtex_costreviewer_value", "_avtex_sseb_value", "_avtex_ssa_value", "_avtex_tepuserid_value"]);
    var isExcluded = false;
    if (submissionRecord.length > 0) {
        var shouldExclude = [];
        var shouldInclude = [];
        if (submissionRecord[0]["_avtex_contractingbranchchiefuserid_value"] != null) {
            shouldExclude.push(removeCurlyBrackets(submissionRecord[0]["_avtex_contractingbranchchiefuserid_value"]));
        }
        if (submissionRecord[0]["_avtex_programbranchchiefuserid_value"] != null) {
            shouldInclude.push(removeCurlyBrackets(submissionRecord[0]["_avtex_programbranchchiefuserid_value"]));
        }
        if (submissionRecord[0]["_avtex_contractingofficeruserid_value"] != null) {
            shouldExclude.push(removeCurlyBrackets(submissionRecord[0]["_avtex_contractingofficeruserid_value"]));
        }
        if (submissionRecord[0]["_avtex_costreviewer_value"] != null) {
            shouldExclude.push(removeCurlyBrackets(submissionRecord[0]["_avtex_costreviewer_value"]));
        }
        if (submissionRecord[0]["_avtex_sseb_value"] != null) {
            shouldInclude.push(removeCurlyBrackets(submissionRecord[0]["_avtex_sseb_value"]));
        }
        if (submissionRecord[0]["_avtex_ssa_value"] != null) {
            shouldInclude.push(removeCurlyBrackets(submissionRecord[0]["_avtex_ssa_value"]));
        }
        if (submissionRecord[0]["_avtex_tepuserid_value"] != null) {
            shouldInclude.push(removeCurlyBrackets(submissionRecord[0]["_avtex_tepuserid_value"]));
        }
        for (var i = 0; i < shouldExclude.length; i++) {
            if (userId == shouldExclude[i]) {
                isExcluded = true;
                console.log("Should be excluded");
                break;
            }
        }
        for (var i = 0; i < shouldInclude.length; i++) {
            if (userId == shouldInclude[i]) {
                isExcluded = false;
                console.log("Should NOT be excluded");
                break;
            }
        }
    }
    return isExcluded;
}

// found while working on 2356
function VerifyMembershipContractingGroupTeam(formContext) {
    LoadFormContext(formContext);
    debugger;
    var isMember = false;
    // fetch user's team affiliations
    var associatedTeams = FetchUserTeamMembership();
    // 
    var contractingGroupTeam = FetchRecordsWithFilter("team", "filter=name eq 'Contracting Group'", ["teamid"]);
    if (contractingGroupTeam.length > 0) {
        var memberIfPopulated = [];
        memberIfPopulated = associatedTeams.filter(function (value) { return value == contractingGroupTeam[0]["teamid"]; });
        if (memberIfPopulated.length > 0) {
            isMember = true;
        }
    } else {
        parentXrmPage.ui.setFormNotification("'Contracting Group' team has not been configured. Please consult with your System Administrator.", "WARNING", "noTeam");
    }
    //
    return isMember;
}
function FetchUserTeamMembership() {
    var userTeamMembership = [];
    var req = new XMLHttpRequest();
    var url = getClientUrl() + "/api/data/v9.2/teammemberships?$select=teamid&$filter=systemuserid eq " + userId;

    req.open("GET", url, false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 200) {
                var results = JSON.parse(this.response).value;
                for (var i = 0; i < results.length; i++) {
                    userTeamMembership.push(results[i]["teamid"]);
                }
            }
            else {
                console.log(this.statusText);
            }
        }
    };
    req.send();

    return userTeamMembership;
}

function UpdateRecordById(entityName, entityId, attributeName, attributeValue) {
    var dataObject = {};
    dataObject[attributeName] = attributeValue;
    
    var fetchedRecord = null;
    var req = new XMLHttpRequest();
    req.open("PATCH", getClientUrl() + "/api/data/v9.2/" + FetchEntitySetName(entityName) + "(" + entityId + ")", false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 204) {
                console.log("Successful update");
            }
            else {
                var responseError = JSON.parse(this.response);
                if (typeof responseError.error != "undefined") {
                    //
                    var compositeMessage = responseError.error["message"];
                    var alertStrings = { text: compositeMessage, title: "Error" };
                    var alertOptions = { height: 120, width: 260 };
                    parent.Xrm.Navigation.openAlertDialog(alertStrings, alertOptions).then(
                        function (success) {
                            console.log("Error Alert dialog closed");
                        },
                        function (error) {
                            console.log(error.message);
                        }
                    );
                    //
                    console.log(responseError.error["message"]);
                }
            }
        }
    };
    req.send(JSON.stringify(dataObject));
}

function VerifyRequiredQuestionsAnswered(entityId) {
    var requiredQuestionMessage = "";
    var allAnswered = true;
    var questionList = FetchRecordsWithFilter("av_question", "filter=_av_workflowstepid_value eq '" + removeCurlyBrackets(entityId) +
        "' and av_isrequired eq true",
        ["av_response", "av_responsedatatype", "av_numericrange", "av_plainnumber", "av_text", "av_dateresponse", "av_currencyresponse", "av_triplebooleanresponse", "av_acceptabilityresponse", "avtex_negotiationresponse"]);
    for (var i = 0; i < questionList.length; i++) {
        var responseType = questionList[i]["av_responsedatatype@OData.Community.Display.V1.FormattedValue"];
        switch (responseType) {
            case "Boolean":
                if (questionList[i]["av_response"] == null) {
                    allAnswered = false;
                }
                break;
            case "Currency":
                if (questionList[i]["av_currencyresponse"] == null) {
                    allAnswered = false;
                }
                else {
                    if (questionList[i]["av_currencyresponse"] == 0) {
                        allAnswered = false;
                    }
                }
                break;
            case "Date":
                if (questionList[i]["av_dateresponse"] == null) {
                    allAnswered = false;
                }
                break;
            case "Numeric Range":
                if (questionList[i]["av_numericrange"] == null) {
                    allAnswered = false;
                }
                else {
                    if (questionList[i]["av_numericrange"] == 0) {
                        allAnswered = false;
                    }
                }
                break;
            case "Plain Number":
                if (questionList[i]["av_plainnumber"] == null) {
                    allAnswered = false;
                }
                else {
                    if (questionList[i]["av_plainnumber"] == 0) {
                        allAnswered = false;
                    }
                }
                break;
            case "Text":
                if (questionList[i]["av_text"] == null) {
                    allAnswered = false;
                }
                else {
                    if (questionList[i]["av_text"] == "") {
                        allAnswered = false;
                    }
                }
                break;
            case "Triple Boolean":
                if (questionList[i]["av_triplebooleanresponse@OData.Community.Display.V1.FormattedValue"] == "Unavailable") {
                    allAnswered = false;
                }
                break;
            case "Acceptability":
                if (questionList[i]["av_acceptabilityresponse"] == null) {
                    allAnswered = false;
                }
                break;
            case "Negotiation":
                if (questionList[i]["avtex_negotiationresponse"] == null) {
                    allAnswered = false;
                }
                break;
        }
    }
    if (!allAnswered){
        requiredQuestionMessage = "At least one required question has not been answered. Please review them and try again.";
    }
    return requiredQuestionMessage;
}

function CheckOptionalFilter(dispositionId, submissionId){
    // Check optional filter
    debugger;
    var optionalFilterMessage = "";
    var optionalFilter;
    for (var i = 0; i < optionalFilterArray.length; i++){
        if (optionalFilterArray[i]["dispositionId"] == dispositionId){
            optionalFilter = optionalFilterArray[i]["optionalFilter"];
            break;
        }
    }
    //
    if (optionalFilter != null) {
        var roleToCheckEntity = FetchRecord("avtex_dispositionoptionalfilter", optionalFilter, ["avtex_logicalname", "avtex_name"]);
        var roleToCheck = "_" + roleToCheckEntity["avtex_logicalname"] + "_value";
        // Assumption: that this optional filter is always a lookup to systemuser.
        var personaToCheckRecord = FetchRecord("av_submission", submissionId, [roleToCheck]);
        var personaToCheckId = "";
        if (personaToCheckRecord != null) {
            personaToCheckId = removeCurlyBrackets(personaToCheckRecord[roleToCheck]);
        }
        if ((personaToCheckRecord != null && typeof personaToCheckId != "undefined" && personaToCheckId.toLowerCase() != removeCurlyBrackets(userId).toLowerCase()) || typeof personaToCheckId == "undefined") {
            optionalFilterMessage = "'" + roleToCheckEntity["avtex_name"] + "' is empty or it doesn't match current user.";
        } 
    }
    return optionalFilterMessage;
}

function FetchRecordsWithFilter(entityName, filter, fieldArray) {
    var selectFilter = "";
    if (fieldArray != null && fieldArray.length > 0) {
        for (var i = 0; i < fieldArray.length; i++) {
            selectFilter += fieldArray[i] + ",";
        }
        selectFilter = "?$select=" + selectFilter.substring(0, selectFilter.length - 1);
    }
    if (filter != null && filter != "") {
        if (selectFilter != "") {
            selectFilter = selectFilter + "&$" + filter;
        } else {
            selectFilter = selectFilter + "?$" + filter;
        }
    }
    var fetchedRecord = null;
    var req = new XMLHttpRequest();
    req.open("GET", getClientUrl() + "/api/data/v9.1/" + FetchEntitySetName(entityName) + selectFilter, false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 200) {
                fetchedRecord = JSON.parse(this.response).value;
            }
            else {
                console.log(this.statusText);
            }
        }
    };
    req.send();
    return fetchedRecord;
}

function FetchEntitySetName(entityName) {
    var req = new XMLHttpRequest();
    req.open("GET", getClientUrl() + "/api/data/v9.1/EntityDefinitions(LogicalName='" + entityName + "')?$select=EntitySetName", false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 200) {
                var result = JSON.parse(this.response);
                entitySetName = result["EntitySetName"];
            }
            else {
                console.log(this.statusText);
            }
        }
    };
    req.send();
    return entitySetName;
}

function FetchOptionsetFromMetadata(entityName, attributeName) {
    // SAMPLE: https://bardadev.api.crm9.dynamics.com/api/data/v9.2/EntityDefinitions(LogicalName='av_workflowstep')/Attributes(LogicalName='av_iscompleted')/Microsoft.Dynamics.CRM.PicklistAttributeMetadata/OptionSet?$select=Options
    var options= [];
    var req = new XMLHttpRequest();
    req.open("GET", getClientUrl() + "/api/data/v9.2/EntityDefinitions(LogicalName='" + entityName + "')/Attributes(LogicalName='" + attributeName + "')/Microsoft.Dynamics.CRM.PicklistAttributeMetadata/OptionSet?$select=Options", false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 200) {
                var result = JSON.parse(this.response);
                options = result["Options"];
            }
            else {
                console.log(this.statusText);
            }
        }
    };
    req.send();
    return options;
}

function FetchRecord(entityName, entityId, fieldArray) {
    var selectFilter = "";
    if (fieldArray != null && fieldArray.length > 0) {
        for (var i = 0; i < fieldArray.length; i++) {
            selectFilter += fieldArray[i] + ",";
        }
        selectFilter = "?$select=" + selectFilter.substring(0, selectFilter.length - 1);
    }
    var fetchedRecord = null;
    var req = new XMLHttpRequest();
    req.open("GET", getClientUrl() + "/api/data/v9.2/" + FetchEntitySetName(entityName) + "(" + removeCurlyBrackets(entityId) + ")" + selectFilter, false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 200) {
                fetchedRecord = JSON.parse(this.response);
            }
            else {
                console.log(this.statusText);
            }
        }
    };
    req.send();
    return fetchedRecord;
}


function FetchGlobalOptionsetFromMetadata(entityName, attributeName) {
    // SAMPLE: https://bardadev.api.crm9.dynamics.com/api/data/v9.2/EntityDefinitions(LogicalName='av_question')/Attributes(LogicalName='av_acceptabilityresponse')/Microsoft.Dynamics.CRM.PicklistAttributeMetadata?$select=LogicalName&$expand=OptionSet,GlobalOptionSet
    var options = [];
    var req = new XMLHttpRequest();
    req.open("GET", getClientUrl() + "/api/data/v9.2/EntityDefinitions(LogicalName='" + entityName + "')/Attributes(LogicalName='" + attributeName + "')/Microsoft.Dynamics.CRM.PicklistAttributeMetadata?$select=LogicalName&$expand=OptionSet,GlobalOptionSet", false);
    req.setRequestHeader("OData-MaxVersion", "4.0");
    req.setRequestHeader("OData-Version", "4.0");
    req.setRequestHeader("Accept", "application/json");
    req.setRequestHeader("Content-Type", "application/json; charset=utf-8");
    req.setRequestHeader("Prefer", "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"");
    req.onreadystatechange = function () {
        if (this.readyState === 4) {
            req.onreadystatechange = null;
            if (this.status === 200) {
                var result = JSON.parse(this.response);
                options = result["OptionSet"].Options;
            }
            else {
                console.log(this.statusText);
            }
        }
    };
    req.send();
    return options;
}


function removeCurlyBrackets(stringToClean) {
    if (stringToClean != null && stringToClean != "") {
        return stringToClean.replace("{", "").replace("}", "");
    }
}

function getClientUrl() {
    //Get the organization URL
    return parentXrmPageContext.getClientUrl();
}

function LoadFormContext(formContext) {
    if (parentXrmPage == null) {
        // For 9.0 and webresources
        if (typeof formContext != "undefined") {
            if (typeof formContext.getFormContext != "undefined") {
                parentXrmPage = formContext.getFormContext();
            } else {
                parentXrmPage = formContext;
            }
        } else if (typeof parent.Xrm != "undefined") {
            parentXrmPage = parent.Xrm.Page;
        } else {
            parentXrmPage = window.top.opener.Xrm.Page;
        }
        if (typeof parent.Xrm != "undefined" &&
            typeof parent.Xrm.Utility != "undefined" &&
            typeof parent.Xrm.Utility.getGlobalContext != "undefined") {
            // 9.0 +
            parentXrmPageContext = parent.Xrm.Utility.getGlobalContext();
            userId = parentXrmPageContext.userSettings.userId;
        } else if (parentXrmPage.context) {
            //pre 9.0
            parentXrmPageContext = parentXrmPage.context;
            userId = parentXrmPageContext.getUserId();
        }
    }
}
