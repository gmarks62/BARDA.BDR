$(document).ready(function () {

    $(".entitylist.entity-grid").on("loaded", function () {

        $(this).children(".view-grid").find("tr[data-entity='avtex_portaltechwatchrequest']").each(function () {
            var status = -1;
            if($(this).find("td[data-attribute='avtex_externalstatus']").attr('data-value') != undefined)
            {
                status = JSON.parse($(this).find("td[data-attribute='avtex_externalstatus']").attr('data-value')).Value;
            }
            
            //If Submitted, change the url to the submitted page
            var guid = $(this)[0].dataset.id;
            $($(this).find("a.details-link")[0]).attr('href', $($(this).find("a.details-link")[0]).attr('href') + "&rec=" + guid);
            
            if(status != 1)
            {
                $($(this).find("a.details-link")[0]).attr('href', $($(this).find("a.details-link")[0]).attr('href').replace('Edit', 'submitted'));
            }

        });

    });
});