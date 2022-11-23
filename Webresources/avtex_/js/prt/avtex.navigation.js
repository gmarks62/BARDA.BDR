/**
 * Avtex Solutions LLC
 * Description: Helper functions for the Xrm.Navigation methods
 * Xrm Version: 9.x
 * 
 * Xrm.Navigation (Client API reference):
 * https://docs.microsoft.com/en-us/dynamics365/customer-engagement/developer/clientapi/reference/xrm-navigation
 * 
 * Dynamics 365 Developer Guide: 
 * https://docs.microsoft.com/en-us/dynamics365/customer-engagement/developer/developer-guide?view=dynamics-ce-odata-9 
 */


if (typeof Avtex == "undefined") {
    Avtex = {};
}

Avtex.Navigation = {

    /**
    * @function openForm
    * @description Helper function to dynamically pass parameters to Xrm.Navigation.openForm.
    * @param {string} entity name -  entity to open.
    * @param {string} id - parent entity id if parentName value is passed, else the entityId to open.
    * @param {string} parentName - parent entity.
    * @param {boolean} useQuickCreate - open the quick create form of the entity, 0/false for no, 1/true for yes.
    * @param {string} parameterName - form parameter name to pass to entity i.e regardingobjectid
    * @param {string} parameterValue - form parameter value 
    *    For more info on Xrm.Navigation.openForm, see:
    *    https://docs.microsoft.com/en-us/dynamics365/customer-engagement/developer/clientapi/reference/xrm-navigation/openform    
    * @returns nothing
    */
    openForm: function (entity, entityId, parentName, useQuickCreate, parameterName, parameterValue) {

        //debugger;    
        var parent = {
            entityType: parentName,
            id: entityId[0]
        };

        var entityFormOptions = {};
        entityFormOptions["entityName"] = entity;
        entityFormOptions["entityId"] = entityId[0];

        if(Boolean(parentName)){
           entityFormOptions["createFromEntity"] = parent;
           entityFormOptions["entityId"] = null;
        }
        entityFormOptions["useQuickCreateForm"] = useQuickCreate;        
       
        var formParameters = {};
        formParameters[parameterName] = parameterValue[0];
        var result = { success: true, message: entityFormOptions }

         // Open the form.
         Xrm.Navigation.openForm(entityFormOptions).then(
            function (success) {
                Avtex.Navigation.logResult(result);
            },
            function (error) {
                result.success = false, result.message = error;
                Avtex.Navigation.logResult(result);
            });
    },
   
    logResult: function (res) {

        if (typeof console === "undefined")
            return;
        //console.log(res);
    }


}