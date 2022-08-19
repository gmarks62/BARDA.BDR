var removeSubTypes = {};

function addFilters(dropdownId, gridId, columnFilter)
{
  $("#" + dropdownId).change(function () {

    removeSubTypes[gridId] = true;
    $("#" + gridId).find(".disassociate-link").click()

  })

  //Filter Project Sub Types by the selected Product Type
  $($("#" + gridId +" .entity-grid")[0]).on("loaded", function () {

    //Keep removing items, until they are gone.
    if (removeSubTypes[gridId] == true) {

      if ($("#" + gridId).find(".disassociate-link").length > 0) {
        addOverlay(gridId);
        $("#" + gridId).find(".disassociate-link").click()
      }
      else {
        removeSubTypes[gridId] = false;
        removeOverlay(gridId);
      }
    }

    $("#" + gridId + " div").children(".view-toolbar.grid-actions.clearfix").find("a").click(function () {
      var selectedType = $("#" + dropdownId + " option:selected").val();

      $(".entity-grid.associate-lookup").on("loaded", function () {
        $(this).children(".view-grid").find("td[data-attribute='" + columnFilter + "']").each(function (i, e) {
          var value = $(this).data(value);
          if (value.value.Id == selectedType) {
            $(this).closest('tr').css("visibility", "visible");
          }
          else {
            $(this).closest('tr').css("visibility", "collapse");
          }
        });
      });
    });
  });

}


function addOverlay(gridId){
<<<<<<< HEAD
  $("#" + gridId).closest(".control").css("position", "relative");
  $("#" + gridId).closest(".control").prepend("<div class='overlay' style='background-color: rgba(255, 255, 255, 0.85);position: absolute;left: 0;right: 0;top: 0;bottom: 0;z-index: 1;text-align: center;padding: 5px;font-style: italic;'>Please wait while existing subtypes are removed...</div>")
}

function removeOverlay(){
  $("#" + gridId).closest(".control").css("position", "");
  $("#" + gridId).closest(".control").find(".overlay").remove();
=======
  //$("#" + gridId).closest(".control").css("position", "relative");
  //$("#" + gridId).closest(".control").prepend("<div class='overlay' style='background-color: rgba(255, 255, 255, 0.85);position: absolute;left: 0;right: 0;top: 0;bottom: 0;z-index: 1;text-align: center;padding: 5px;font-style: italic;'>Please wait while existing subtypes are removed...</div>")
}

function removeOverlay(){
  //$("#" + gridId).closest(".control").css("position", "");
  //$("#" + gridId).closest(".control").find(".overlay").remove();
>>>>>>> Sprint-Dev
}