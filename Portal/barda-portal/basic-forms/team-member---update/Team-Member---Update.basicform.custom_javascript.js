$( document ).ready(function() {
   $("#avtex_portalsubmission").parents('td').hide();
  

  makeNotRequired("av_firstname");
    makeRequired("av_firstname");
    markRequiredField("av_firstname");

    makeNotRequired("av_lastname");
    makeRequired("av_lastname");
    markRequiredField("av_lastname");

    makeNotRequired("avtex_name");
    makeRequired("avtex_name");
    markRequiredField("avtex_name");
});

{% include "BasicForms-RequiredField-Functions" %}
