$(document).ready(function () {
    product_setProductTypeOnChange();
    product_setOtherCheckboxOnChange();

    //Filter Project Sub Types by the selected Product Type
    $($("#Summary_ProductSubTypes .entity-grid")[0]).on("loaded", function () {
        $("#Summary_ProductSubTypes div").children(".view-toolbar.grid-actions.clearfix").find("a").click(function () {
            var selectedProductType = $("#avtex_mainproducttypeid option:selected").val();
    
            $(".entity-grid.associate-lookup").on("loaded", function () {
                $(this).children(".view-grid").find("td[data-attribute='avtex_producttypeid']").each(function (i, e) {
                    var value = $(this).data(value);
                    if (value.value.Id == selectedProductType) {
                        $(this).closest('tr').css("visibility", "visible");
                    }
                    else {
                        $(this).closest('tr').css("visibility", "collapse");
                    }
                });
            });
        });
    });

    //Filter Threat Areas by the selected Thread Area Group
    $($("#Summary_Threat_Areas .entity-grid")[0]).on("loaded", function () {
        $("#Summary_Threat_Areas div").children(".view-toolbar.grid-actions.clearfix").find("a").click(function () {
            var selectedThreatGroup = $("#avtex_threatareagroupid option:selected").val();
    
            $(".entity-grid.associate-lookup").on("loaded", function () {
                $(this).children(".view-grid").find("td[data-attribute='avtex_threatareagroupid']").each(function (i, e) {
                    var value = $(this).data(value);
                    if (value.value.Id == selectedThreatGroup) {
                        $(this).closest('tr').css("visibility", "visible");
                    }
                    else {
                        $(this).closest('tr').css("visibility", "collapse");
                    }
                });
            });
        });
    });

});

function product_setOtherCheckboxOnChange() {
    //$avtex_sourcesample_otherspecify
    //$avtex_productcategory_otherspecify
    //$avtex_indication_otherspecify
    //$avtex_route_otherspecify

}
function product_setProductTypeOnChange() {
    $("#avtex_mainproducttypeid").change(onProductTypeChange);
    onProductTypeChange();
    //Other Checkboxes
}
function onProductTypeChange() {
    //hide Indication
    $('[data-name="tab_Step5_section_Indication"]').parent().hide();
    //hide Route
    $('[data-name="tab_Step5_section_Route"]').parent().hide();
    //hide Product Category 
    $('[data-name="tab_Step5_section_ProductCategory"]').parent().hide();
    //hide Source Sample
    $('[data-name="tab_Step5_section_SourceSample"]').parent().hide();
    //hide Temperature
    $('[data-name="tab_Step5_section_Temperature"]').parent().hide();
    //hide Stability
    $('[data-name="tab_Step5_section_Stability"]').parent().hide();
    //hide Efficacy
    $('[data-name="tab_Step5_section_Efficacy"]').parent().hide();
    //debugger;
    var sel = document.getElementById("avtex_mainproducttypeid");
    //<option value="857220003">Other</option>
    switch (sel.options[sel.selectedIndex].value) {
        case "20c0b69f-7874-ec11-8f8e-001dd801e3d4": //<option value="20c0b69f-7874-ec11-8f8e-001dd801e3d4">Vaccine</option>
            //show Proposed Indication for Use
            $('[data-name="tab_Step5_section_Indication"]').parent().show();
            //show Route of Administration
            $('[data-name="tab_Step5_section_Route"]').parent().show();
            //show Efficacy
            $('[data-name="tab_Step5_section_Efficacy"]').parent().show();
            //show Product Stability
            $('[data-name="tab_Step5_section_Stability"]').parent().show();
            //show Temperature
            $('[data-name="tab_Step5_section_Temperature"]').parent().show();
            break;
        case "b2a0a699-7874-ec11-8f8e-001dd801e3d4": //<option value="b2a0a699-7874-ec11-8f8e-001dd801e3d4">Device</option>
            //show Source Sample
            $('[data-name="tab_Step5_section_SourceSample"]').parent().show();
            break;
        case "c1a0a699-7874-ec11-8f8e-001dd801e3d4": //<option value="c1a0a699-7874-ec11-8f8e-001dd801e3d4">Therapeutic</option>
            //show Proposed Indication for Use
            $('[data-name="tab_Step5_section_Indication"]').parent().show();
            //show Route of Administration
            $('[data-name="tab_Step5_section_Route"]').parent().show();
            //show Efficacy
            $('[data-name="tab_Step5_section_Efficacy"]').parent().show();
            //show Product Stability
            $('[data-name="tab_Step5_section_Stability"]').parent().show();
            //show Temperature
            $('[data-name="tab_Step5_section_Temperature"]').parent().show();
            break;
        case "32c0b69f-7874-ec11-8f8e-001dd801e3d4": //<option value="32c0b69f-7874-ec11-8f8e-001dd801e3d4">Other</option>
            $('[data-name="tab_Step5_section_ProductCategory"]').parent().show();
            break;
    }
}