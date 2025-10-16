$(document).ready(function () {

  $(".entitylist.entity-grid").on("loaded", function () {

    $(this).children(".view-grid").find("tr[data-entity='avtex_abstracttechnicalreview']").each(function () 
    {
      var trguid = $(this)[0].dataset.id;
      var subguid= JSON.parse($(this).find('td:eq(1)')[0].dataset.value).Id
      var statusValue= JSON.parse($(this).find('td:eq(3)')[0].dataset.value).Value
      $(this).find('td:first-child a').attr("href", "/submissions/submission-material?subid=" + subguid + "&trid=" + trguid + "&type=Abstract&status=" + (statusValue == "857220000" ? "Edit" : "Read"))

    });

    if($("#abstractReviews").find(".view-grid").find("tr[data-entity='avtex_abstracttechnicalreview']").length > 0)
    {
        $("#abstractReviews").show();
    }

  });
});