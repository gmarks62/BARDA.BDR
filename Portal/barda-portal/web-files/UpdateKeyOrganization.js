$(document).ready(function () {
  if ($("#avtex_organization_lookupmodal").length == 0) {
    return;
  }

  // Function to wait for dynamically rendered element
  function waitForElement(selector, callback, maxAttempts = 50) {
    var attempts = 0;
    var interval = setInterval(function () {
      if ($(selector).length > 0) {
        clearInterval(interval);
        callback();
      } else {
        attempts++;
        if (attempts >= maxAttempts) {
          clearInterval(interval);
          console.log(
            "Element " +
              selector +
              " not found after " +
              maxAttempts +
              " attempts",
          );
        }
      }
    }, 100); // Check every 100ms
  }

  // Wait for the organization select dropdown to be available
  waitForElement("#avtex_organization_select", function () {
    // Get the initial selected organization text
    var initialOrgName = $("#avtex_organization_select")
      .find("option:selected")
      .text();

    // Create hidden input to store the original organization name
    var hiddenInput = $("<input>")
      .attr("type", "hidden")
      .attr("id", "avtex_original_organization")
      .val(initialOrgName);

    // Append hidden input to the page (after the dropdown)
    $("#avtex_organization_select").after(hiddenInput);

    // Handle dropdown change event
    $("#avtex_organization_select").on("change", function () {
      var selectedOrgName = $(this).find("option:selected").text();
      var originalOrgName = $("#avtex_original_organization").val();

      // Compare selected text to the hidden input value
      if (selectedOrgName !== originalOrgName) {
        console.log(
          "Organization changed from '" +
            originalOrgName +
            "' to '" +
            selectedOrgName +
            "'",
        );

        // Get Portal Submission ID from querystring parameter "REC"
        var urlParams = new URLSearchParams(window.location.search);
        var portalSubmissionId = urlParams.get("REC");

        // Find the Key Organization by Portal SubmissionID AND original name using OData filter
        var filter =
          "$filter=_avtex_portalsubmission_value eq " +
          portalSubmissionId +
          " and avtex_organization eq '" +
          originalOrgName.replace(/'/g, "''") +
          "'";
        var select = "$select=avtex_keypersonnelid,avtex_organization";
        var top = "$top=1";

        // Query the Key Organization entity
        webapi.safeAjax({
          type: "GET",
          url: "/_api/avtex_keypersonnels?" + filter + "&" + select + "&" + top,
          contentType: "application/json",
          success: function (response) {
            if (response && response.value && response.value.length > 0) {
              // Record found, update it with the new organization name
              var keyPersonnelId = response.value[0].avtex_keypersonnelid;

              var patchData = {
                avtex_organization: selectedOrgName,
              };

              // Update the Key Organization record
              webapi.safeAjax({
                type: "PATCH",
                url: "/_api/avtex_keypersonnels(" + keyPersonnelId + ")",
                contentType: "application/json",
                data: JSON.stringify(patchData),
                success: function (res) {
                  console.log("Key Organization updated successfully");
                  console.log(res);

                  // Update the hidden input with the new value
                  $("#avtex_original_organization").val(selectedOrgName);
                },
                error: function (error) {
                  console.error("Error updating Key Organization:", error);
                },
              });
            } else {
              console.log(
                "No matching Key Organization record found for Portal Submission ID: " +
                  portalSubmissionId +
                  " and Organization: " +
                  originalOrgName,
              );
            }
          },
          error: function (error) {
            console.error("Error querying Key Organization:", error);
          },
        });
      } else {
        console.log("Organization unchanged");
      }
    });
  }); // End of waitForElement callback
});
