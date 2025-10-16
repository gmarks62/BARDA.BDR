$(document).ready(function () {

  $(".entitylist.entity-grid").on("loaded", function () {

    $(this).children(".view-grid").find("tr[data-entity='avtex_baatechnicalreview']").each(function () {
      if ($(this).parents('div.entity-grid.entitylist').attr('data-selected-view') == 'efafa874-3a7c-ef11-a671-001dd8038858') {

        webapi.safeAjax({
          type: "GET",
          url: "/_api/avtex_technicaldocuments?$select=avtex_technicaldocumentid,_avtex_submissionid_value&$filter=_avtex_submissionid_value eq '" + JSON.parse($(this).find('td:eq(1)')[0].dataset.value).Id + "'",
          contentType: "application/json",
          context: this,
          success: function (res) {
            var trguid = $(this)[0].dataset.id;
            var tpid = res.value[0].avtex_technicaldocumentid
            var statusValue = JSON.parse($(this).find('td:eq(3)')[0].dataset.value).Value
            $(this).find('td:first-child a').attr("href", "/submissions/technical-proposal-material?tpid=" + tpid + "&trid=" + trguid + "&type=MRA&status=" + (statusValue == "1" ? "Edit" : "Read"))

          }
        });



      }

    });

    if($("#MRAReviews").find(".view-grid").find("tr[data-entity='avtex_baatechnicalreview']").length > 0)
    {
        $("#MRAReviews").show();
    }

  });
});