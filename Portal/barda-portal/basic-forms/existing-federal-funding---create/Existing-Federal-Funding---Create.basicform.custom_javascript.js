$(document).ready(function () {

   $("#avtex_federalfundingtypeid").change(onFederalFundingTypeChange);
    onFederalFundingTypeChange();

});

function onFederalFundingTypeChange(){
    if ($("#avtex_federalfundingtypeid").val() == '4a6a28bc-475a-e911-a971-001dd800d5b0'){//Deparment of Defense
        $("#avtex_federalfundingsubtypeid").parents('td').show();
        }
        else {
            $("#avtex_federalfundingsubtypeid").parents('td').hide();
            $("#avtex_federalfundingsubtypeid").val(null);
        }
}