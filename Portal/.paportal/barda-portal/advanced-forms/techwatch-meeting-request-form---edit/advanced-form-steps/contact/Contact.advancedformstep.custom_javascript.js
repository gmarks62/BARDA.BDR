$(document).ready(function () {
    onDriveAcceleratorOnChange();
    $("#avtex_referralsource_driveaccelerator").change(onDriveAcceleratorOnChange);
});


function onDriveAcceleratorOnChange() {
    if ($('#avtex_referralsource_driveaccelerator').is(":checked")) {
        $("#avtex_accelerators").parents('tr').show();
        addRequiredValidator("avtex_accelerators");
    }
    else {
        $("#avtex_accelerators").parents('tr').hide();
        removeRequiredValidator("avtex_accelerators");
    }
}