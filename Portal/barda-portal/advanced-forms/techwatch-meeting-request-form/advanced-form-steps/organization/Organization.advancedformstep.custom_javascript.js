if ('{{request.params.tw_organization_id}}' != '') {
    {% if request.params.tw_organization_id != null && request.params.tw_organization_id != "" %}
    {% assign account = entities.account[request.params.tw_organization_id] %}
    {% if account %}

    $(document).ready(function () {

        //Address fields
        if ($("#avtex_primaryworksitestreet1").val() == "")
            $("#avtex_primaryworksitestreet1").val('{{ account.address1_line1 }}')
        if ($("#avtex_primaryworksitestreet2").val() == "")
            $("#avtex_primaryworksitestreet2").val('{{ account.address1_line2 }}')
        if ($("#avtex_primaryworksitecity").val() == "")
            $("#avtex_primaryworksitecity").val('{{ account.address1_city }}')
        if ($("#avtex_primaryworksitestateprovince").val() == "")
            $("#avtex_primaryworksitestateprovince").val('{{ account.address1_stateorprovince }}')
        if ($("#avtex_primaryworksitepostalcode").val() == "")
            $("#avtex_primaryworksitepostalcode").val('{{ account.address1_postalcode }}')
        if ($("#avtex_primaryworksitecountry").val() == "")
            $("#avtex_primaryworksitecountry").val('{{ account.address1_country }}')

        if ($("#avtex_organizationdomaintype").val() == "")
            $("#avtex_organizationdomaintype").val('{{ account.avtex_domaintype.Id }}')
        if ($("#avtex_organizationtype").val() == "")
            $("#avtex_organizationtype").val('{{ account.avtex_organizationtype.Id }}')

        //Socio-Economic Fields
        if ($("#avtex_minoritytype").val() == "")
            $("#avtex_minoritytype").val('{{ account.avtex_minorityownedbusiness.Id }}')
        if ($("#avtex_veteranownedbusinesstype").val() == "")
            $("#avtex_veteranownedbusinesstype").val('{{ account.avtex_veteranownedbusinesstypeid.Id }}')
        if ($("#avtex_womanownedbusinesstype").val() == "")
            $("#avtex_womanownedbusinesstype").val('{{ account.avtex_womanownedbusiness.Id }}')
        if ($("#avtex_socioeconomicstatus").val() == "")
            $("#avtex_socioeconomicstatus").val('{{ account.avtex_othersocioeconomicstatus.Id }}')
        if ($("#avtex_organizationsize").val() == "")
            $("#avtex_organizationsize").val('{{ account.avtex_numberofemployees.Id }}')
        if ($("#avtex_organizationrevenue").val() == "")
            $("#avtex_organizationrevenue").val('{{ account.avtex_annualrevenue.Id }}')
        
        //CHECKBOX?
        $("#avtex_registeredsam_" + "{{ account.avtex_samregistered.Value }}").prop("checked", true)
        
        if ($("#avtex_samuei").val() == "")
            $("#avtex_samuei").val('{{ account.avtex_samueiuniqueentityidentifier }}')
        if ($("#avtex_dunsnumber").val() == "")
            $("#avtex_dunsnumber").val('{{ account.avtex_duns }}')
        if ($("#avtex_cagecode").val() == "")
            $("#avtex_cagecode").val('{{ account.avtex_cage }}')
        //if ($("#avtex_naicscode").val() == "")
            //$("#avtex_naicscode").val('{{ account.avtex_organizationtype.Id }}')


        //Remove cookie storing the 
        eraseCookie('tw_organization_id');
    })


    {% endif %}
    {% endif %}
}
