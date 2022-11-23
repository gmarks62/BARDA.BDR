if (typeof PRT === "undefined") {

    PRT = { __namespace : true};

}


PRT.PublicRecord = (function () {

    var $props = {};




    $props.onLoad = function (ctx) {

        var result = { success: true, message: "pass" };

        try{

            showHideMessage(ctx);
        }catch(err)
        {
            result.success = false, result.message = err.message;
        }

        logResult(result);
        return result;
    }

    $props.onChangeReceivedDate = function(ctx, fname){
//debugger;
		var result = { success: true, message: "nothing" };
		try{
			var formContext = ctx.getFormContext();
			PRT.PublicRecord.setReceivedDateDefaultTime(formContext, fname, 8, 0);
        }catch(err){
            result.success = false, result.message = err.message;
        }

        logResult(result);        
    }
    
    $props.setReceivedDateDefaultTime = function(formContext, attributeName, hour, minute){
//debugger;
		var result = { success: true, message: "nothing" };
		try{
			var attribute = formContext.getAttribute(attributeName).getValue();
			if (attribute == null){
				attribute.setValue(new Date());
			}   
			var curDate = attribute.setHours(hour, minute, 0);
			formContext.getAttribute(attributeName).setValue(new Date(curDate));  
			//formContext.data.refresh(save);
                        //document.getElementById("new_datereceived_fabric_combobox-input").value = "8:00 AM";
        }catch(err){
            result.success = false, result.message = err.message;
        }

        logResult(result);   
    }

    $props.onSave = function (ctx) {

        var result = { success: true, message: "pass" };

        logResult(result);
        return result;
    }


    $props.receivedDateValidation = function(ctx, fname) {

        var result = { success: true, message: "nothing" };

        try
        {

            var formContext = ctx.getFormContext();

            if (formContext.ui.getFormType() == 1) {
                var now = new Date();
                var received = formContext.getAttribute(fname).getValue();
                if (received) {
                    if (received > now || received.getHours() > 16) {
                        formContext.getControl(fname).setNotification("The Date Received cannot be set to a date and time in the future.", "date_warning" + fname);

                        result.success = false, result.message = "invalid_date";

                    } else {
                        formContext.getControl(fname).clearNotification("date_warning" + fname);

                        result.success = true, result.message = "valid_date";

                    }
                }

            }
        }catch(err)
        {
            result.success = false, result.message = err.message;
        }


        logResult(result);
        return result;

    }

    $props.perfectedDateValidation = function(ctx, fname) {


        var result = { success: true, message: "nothing" };

        try
        {

            var formContext = ctx.getFormContext();

            var todayAdjusted = new Date();
            todayAdjusted.setHours(16, 30);
            var perfected = formContext.getAttribute(fname).getValue();
            if (perfected) {
                var test = formContext.getAttribute(fname).getValue();
                test.setHours(16, 30);
                var control = formContext.getAttribute(fname);
                control.setValue(test);
                if (control.getValue() > todayAdjusted) {
                    formContext.getControl(fname).setNotification("The Date Perfected cannot be set to a date and time in the future.", "date_warning" + fname);
                    result.success = false, result.message = "invalid_date";
                } else {
                    formContext.getControl(fname).clearNotification("date_warning" + fname);
                    result.success = true, result.message = "valid_date";
                }
            }
        }catch (err)
        {
            result.success = false, result.message = err.message;
        }


        logResult(result);
        return result;
    }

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

    var logResult = function (res) {

        if (typeof console === "undefined")
            return;
        //console.log(res);
    }



    return $props;

})()