if (typeof PRT === "undefined")
{

    PRT = { __namespace: true };

}

PRT.PublicRecordRibbon = (function()
{

    var $props = {};

    $props.cloneAppeal = function (typeCode, entityName, id) {

        var result = { success: true, message: "pass" }

        try{
            Xrm.Navigation.openForm({ entityName: entityName, createFromEntity: { entityType: entityName, id: id } }, {});
        }catch(err){
            result.success = false, result.message = err.message;
        }

        logResult(result);
        return result;

    };

    $props.launchQuickCreate = function(Type, Id) {

       var parentcase = {
            entityType: Type,
            id: Id
        };
        var entityFormOptions = {};
        entityFormOptions["entityName"] = "new_searchreviewtask";
        //entityFormOptions["createFromEntity"] = parentcase;
        entityFormOptions["useQuickCreateForm"] = true;         
       
        var formParameters = {};
        var result = { success: true, message: "pass" }

        // Open the form.
            Xrm.Navigation.openForm(entityFormOptions, formParameters).then(
            function (success) {
                logResult(result);
            },
            function (error) {
                result.success = false, result.message = error.message;
                logResult(result);
            });
    }

    $props.launchQuickCreateApproval = function(Type, Id) {
         var parentcase = {
            entityType: Type,
            id: Id
        };
        var entityFormOptions = {};
        entityFormOptions["entityName"] = "avtex_approval";
        //entityFormOptions["createFromEntity"] = parentcase;
        entityFormOptions["useQuickCreateForm"] = true; 

        
       
        var formParameters = {};
        var result = { success: true, message: "pass" }

        // Open the form.
            Xrm.Navigation.openForm(entityFormOptions, formParameters).then(
            function (success) {
                logResult(result);
            },
            function (error) {
                result.success = false, result.message = error.message;
                logResult(result);
            });

    }

    var logResult = function (res) {

        if (typeof console === "undefined")
            return;
        //console.log(res);
    }


    return $props;

})()

