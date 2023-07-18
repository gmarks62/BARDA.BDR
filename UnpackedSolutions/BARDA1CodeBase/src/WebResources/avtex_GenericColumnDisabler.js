function OnEditableGridRowSelect(gridContext, attributeNames) {
    var attributeArray = attributeNames.split(",");
    for (var i = 0; i < attributeArray.length; i++) {
        gridContext.getFormContext().getData().getEntity().attributes.forEach(function (attribute) {
            if (attribute.getName() === attributeArray[i]) {
                attribute.controls.forEach(function (control) {
                    control.setDisabled(true);
                })
            }
        });
    }
}
