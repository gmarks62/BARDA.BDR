function showHideMessage(ctx) {

    var formContext = ctx.getFormContext();

    var isMessageHidden = formContext.getAttribute("avtex_ismessagehidden").getValue();
    var strMessage = formContext.getAttribute("avtex_alertmessage").getValue();
    var messageType = formContext.getAttribute("avtex_alertmessagetype").getValue();
    switch (parseInt(messageType, 10)) {
        case 1: /* "INFORMATION" */
            messageType = "INFORMATION";
            break;
        case 2: /* "WARNING" */
            messageType = "WARNING";
            break;
        case 3: /* "ERROR" */
            messageType = "ERROR";
            break;
    }
    if (isMessageHidden != true) {
        formContext.ui.setFormNotification(strMessage, messageType, "XrmFormMessageAgent");
    } else {
        formContext.ui.clearFormNotification("XrmFormMessageAgent");
    }
}