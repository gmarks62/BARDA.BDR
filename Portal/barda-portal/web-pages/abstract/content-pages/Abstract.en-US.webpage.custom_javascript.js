$(document).ready(function () {

    function checkSolicitation() {
        var selectedText = $("#avtex_solicitation option:selected").text();
        
        // Remove existing error (prevents duplicates)
        $("#avtex_solicitation_error").remove();

        if (selectedText === "BAA-22-100-SOL-00003") {
            var errorHtml = `
                <div id="avtex_solicitation_error" style="color: red; margin-top: 5px;">
                    All EZ-BAA AOIs under BAA-22-100-SOL-00003 are currently closed. 
                    Please check 
                    <a style="color:red;text-decoration:underline" href="https://drive.hhs.gov/partner.html" target="_blank">
                        https://drive.hhs.gov/partner.html
                    </a> 
                    for current opportunities.
                </div>
            `;

            // Insert error after the select
            $("#avtex_solicitation").after(errorHtml);
        }
    }

    // Run on change
    $("#avtex_solicitation").on("change", checkSolicitation);

    // Optional: run on page load (in case it's preselected)
    checkSolicitation();
});