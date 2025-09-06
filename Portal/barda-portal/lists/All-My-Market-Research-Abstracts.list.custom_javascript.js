$(document).ready(function () {

    var m1 = Math.random();
    var m2 = Math.random();
    var m3 = Math.random();
    var m4 = Math.random();
    var id1 = btoa(m1) + btoa(m2) + btoa(m3) + btoa(m4);
    var id2 = btoa(m4) + btoa(m3) + btoa(m2) + btoa(m1);
    $(".entitylist.entity-grid").on("loaded", function () {

        $(this).children(".view-grid").find("tr[data-entity='avtex_portalsubmission']").each(function () {
            if ($(this).parents('div.entity-grid.entitylist').attr('data-selected-view') == '493e0ac9-0209-ed11-bb3a-001dd803eb7f' || $(this).parents('div.row').parents('div.entitylist').prev().prev().text() == "Market Research Abstracts") {
                if ($(this).find('td:first-child').text() == "") {

                    var id = $(this).attr('data-id');
                    $(this).find('td:first-child')[0].innerText = "UNTITLED";
                    if ($(this).find('td:first-child')[0].innerHTML == "UNTITLED") {

                        var query = '?ID=' + btoa(id1) + "&REC=" + id + "&R=" + btoa(id2);
                        $(this).find('td:first-child')[0].innerHTML = "<a href='/baa/market-research-abstract/" + query + "' class='details-link has-tooltip' data-toggle='tooltip' title='View details' data-original-title='View details'>UNTITLED</a>";
                    }
                }
                else {
                    var guid = $(this)[0].dataset.id;
                    var name = $(this).find('td:first-child').text();
                    var status = $(this).find("td[data-attribute='avtex_submissionstatus']").attr('data-value');
                    //if ($(this).find("td[data-attribute='avtex_name']")[0].innerHTML.indexOf("href=\"#\"") > -1) {
                        var query = '?ID=' + btoa(id1) + "&REC=" + guid + "&R=" + btoa(id2);
                        $(this).find("td[data-attribute='avtex_name']")[0].innerHTML = "<a href='/baa/market-research-abstract/" + query + "' class='details-link has-tooltip' data-toggle='tooltip' title='View details'>" + name + "</a>";
                    //}
                    if (status.indexOf("857220005") == -1) {//readonly
                        var url = $(this).find("td[data-attribute='avtex_name']")[0].innerHTML.replace("market-research-abstract", "market-research-abstract-submitted");
                        $(this).find("td[data-attribute='avtex_name']")[0].innerHTML = url;
                    }
                }
            }
            
        });

    });
});