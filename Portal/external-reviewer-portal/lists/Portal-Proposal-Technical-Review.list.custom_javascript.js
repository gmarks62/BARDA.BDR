$(document).ready(function () {

  $(".entitylist.entity-grid").on("loaded", function () {

    $(this).children(".view-grid").find("tr[data-entity='avtex_baatechnicalreview']").each(function () 
    {
      if ($(this).parents('div.entity-grid.entitylist').attr('data-selected-view') == 'e65d0134-3b7c-ef11-a671-001dd803b913')
      {

        webapi.safeAjax({
          type: "GET",
          url: "/_api/avtex_technicaldocuments?$select=avtex_technicaldocumentid,_avtex_submissionid_value&$filter=_avtex_submissionid_value eq '" + JSON.parse($(this).find('td:eq(1)')[0].dataset.value).Id + "'",
          contentType: "application/json",
          context: this,
          success: function (res) {
            var trguid = $(this)[0].dataset.id;
            var tpid = res.value[0].avtex_technicaldocumentid
            var statusValue = JSON.parse($(this).find('td:eq(3)')[0].dataset.value).Value
            $(this).find('td:first-child a').attr("href", "/submissions/technical-proposal-material?tpid=" + tpid + "&trid=" + trguid + "&type=" + (statusValue == "2" || statusValue == "3" ? "ProposalFinal" : "ProposalPrescore") +"&status=" + (statusValue == "1" || statusValue == "2" ? "Edit" : "Read"))

          }
        });

      }
      
    });

    if($("#proposalReviews").find(".view-grid").find("tr[data-entity='avtex_baatechnicalreview']").length > 0)
    {
        $("#proposalReviews").show();
    }

  });
});