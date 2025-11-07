$(document).ready(function () {
    // Select the target node.
    $("#SharePointPortalDocuments").find(".add-folder").hide();
    $("#UpdateButton").hide();
  
    var target = document.querySelector(".sharepoint-loading");
  
    //Add Text area for comments
    $("#EntityFormControl").after(`
                  <div id="FileComments" style='display:none'>
                      <h3>Add comments for the selected file</h3>
                      <textarea class="textarea form-control " placeholder="Enter your comments here..." rows="4" style="width:100%;"></textarea>
                      
                      <div class="pull-right" id="commentsActions">
                      <input id="commentsCancel" class="btn btn-secondary" value="Cancel"></input>  <input id="commentsSave" class="btn btn-primary" value="Save"></input> 
                      </div>
                      
                  </div>
                 `);
  
    // Create an observer instance.
    var observer = new MutationObserver(function (mutations) {
      //Remove the delete button and since that was the only option, delete the full action dropdown
      $("#FileComments").hide();
      var index = $(".delete-link").closest("td").index();
      $(".delete-link")
        .closest("td")
        .each(function () {
          $(this).remove();
        });
  
      $("div.sharepoint-grid.subgrid").find("table thead th:eq(2)").remove();
  
      //Remove the "New folder" button when at root
      if (
        $("div.sharepoint-grid.subgrid").attr("data-folderpath") == undefined ||
        $("div.sharepoint-grid.subgrid").attr("data-folderpath") == ""
      ) {
        $("#SharePointPortalDocuments").find(".add-folder").hide();
        $("#SharePointPortalDocuments").find(".add-file").hide();
      } else {
        $("#SharePointPortalDocuments").find(".add-folder").show();
        $("#SharePointPortalDocuments").find(".add-file").show();
      }
  
      $(".sp-item[data-foldername='\"/\"']")
        .find(".sharepoint-custom-underline")
        .html("<span>Up to All Folders</span>");
  
      //Handle highlighting click event:
      //const rowSel = ".sp-item[data-filename]:not([data-filename=''])";
      
      //Temp, until live:
      const rowSel = ".DONOTUSEYET"
  
      // Click handler for the rows
      $(document).on("click", rowSel, function (e) {
        e.stopPropagation(); // prevent the "click anywhere" handler from firing
        $(".sp-item").removeClass("highlighted");
        $("#commentsNotifications").remove();
        $(this).addClass("highlighted");
        $("#FileComments").show();
        $("#FileComments textarea").val("Loading comments...")
        $("#FileComments textarea").attr("disabled", "disabled");
        
        //Load Comments
        var flowUrl =
          "https://prod-06.usgovtexas.logic.azure.us:443/workflows/aa82e34db44e4f1f8bcf9455359acbe7/triggers/manual/paths/invoke?api-version=2016-06-01&sp=%2Ftriggers%2Fmanual%2Frun&sv=1.0&sig=2YU3TBanu081mW4OvZ3FxCelDI-MURdSUQcSQSc_dsY";
        let payload = getHighlightedFileInfo();
        LaunchWebhook(flowUrl, payload, true)
          .then(function (data) {
              $("#FileComments textarea").removeAttr("disabled");
            $("#FileComments textarea").val(data.comments);
          })
          .catch(function (err) {
            console.error("Webhook error:", err);
          });
      });
  
      // Click handler for anywhere else
      $("#commentsCancel").on("click", function (e) {
        const clickedInsideComments =
          $(e.target).closest("#FileComments").length > 0; // use "#FileComments" if using an id
        const clickedRow = $(e.target).closest(rowSel).length > 0;
        //if (!clickedInsideComments && !clickedRow) {
          setTimeout(function () {
            $(".sp-item").removeClass("highlighted");
            $("#FileComments").hide(); // or #FileComments
            $("#FileComments textarea").val("");
          }, 100);
        //}
      });
    });
  
    // Pass in the target node, as well as the observer options.
    observer.observe(target, {
      attributes: true,
      childList: true,
      characterData: true,
    });
  
    // Inject functionality to preserve uploader info
    if ($(".btn-primary[title='Add files']")) {
      $(".btn-primary[title='Add files']").on("click", function () {
        GetSelectedFile();
      });
    }
  
    function GetSelectedFile() {
      if ($("input[name='file']")) {
        var fileNumber = $("input[name='file']")[0].files.length;
        var fileList = [];
        for (var i = 0; i < fileNumber; i++) {
          fileList.push($("input[name='file']")[0].files[i].name);
        }
  
        var value =
          $("input[name='file']").val() === ""
            ? "Undefined"
            : $("input[name='file']").val();
        var sourceinfo = "";
        var entityName = "";
        var entityId = "";
        var folderName = "";
  
        if (value.indexOf("\\") != -1) {
          value = value.substring(value.lastIndexOf("\\") + 1);
  
          if ($("p.form-control-static-addfile.destination-folder")) {
            folderName = $(
              "p.form-control-static-addfile.destination-folder"
            ).text();
            folderName = folderName.replace("/", "");
          }
  
          if ($("div.form-horizontal.add-file")) {
            sourceinfo = $("div.form-horizontal.add-file").attr("data-target");
  
            if (sourceinfo != "") {
              var sourceParsed = JSON.parse(sourceinfo);
              entityName = sourceParsed.LogicalName;
              entityId = sourceParsed.Id;
            }
          }
        }
  
        var uploaderName = "{{user.fullname}}";
        var flowUrl = "{{settings['FLOW/DocumentLogCreateEntry']}}";
        var payload = {};
        payload["entityname"] = entityName;
        payload["entityid"] = entityId;
        payload["folder"] = folderName;
        payload["uploadedby"] = uploaderName;
  
        for (var i = 0; i < fileNumber; i++) {
          payload["filename"] = fileList[i];
          LaunchWebhook(flowUrl, payload, true);
        }
      }
    }
  
    function LaunchWebhook(url, data, runasync) {
      return $.ajax({
        url: url,
        method: "POST",
        async: runasync,
        headers: {
          "OData-MaxVersion": "4.0",
          "OData-Version": "4.0",
          Accept: "application/json",
          "Content-Type": "application/json; charset=utf-8",
        },
        data: JSON.stringify(data),
      })
        .then(function (response, textStatus, jqXHR) {
          //console.log("Flow called successfully");
          return response; // resolves promise with the server's response
        })
        .catch(function (jqXHR, textStatus, errorThrown) {
          let errMsg = "";
          try {
            errMsg = JSON.parse(jqXHR.responseText).error.message;
          } catch (e) {
            errMsg = errorThrown || textStatus;
          }
          //console.error("Flow FAILED!!");
          //console.error(errMsg);
          return $.Deferred().reject(errMsg); // reject promise
        });
    }
  
    if ($("input[name='overwrite']:checked").attr("checked")) {
      $("input[name='overwrite']:checked").attr("checked", false);
    }
  
    $("input[name='overwrite']").hide();
    $("input[name='overwrite']").parent().hide();
  
    //Trigger action when the text is changed in the textarea:
    // Track original value on focus
    $(document).on("focus", "#FileComments textarea", function () {
      $(this).data("original", $(this).val());
    });
  
    // Check if changed on blur
    $("#commentsSave").on("click", function () {
      const original = $(this).data("original");
      const current = $(this).val();

      $("#commentsActions").after(`<div id="commentsNotifications" style="clear:both" class="alert alert-info" role="alert">
                 Saving Comments...
             </div>`);
  
      if (current !== original) {
        //Get data from highlighted row
        //Load Comments
        var flowUrl =
          "https://prod-56.usgovtexas.logic.azure.us:443/workflows/599671147e8d45c6b9f25a20ef9e15b8/triggers/manual/paths/invoke?api-version=2016-06-01&sp=%2Ftriggers%2Fmanual%2Frun&sv=1.0&sig=UIjElzQWaNlyh2TqYVbRzRy7-H118VDNtbunsXQLTBk";
        let payload = getHighlightedFileInfo();
        payload["Comment"] = $("#FileComments textarea").val();
        LaunchWebhook(flowUrl, payload, true)
          .then(function (data) {
            console.log("success");
            $("#commentsNotifications").remove();
            $("#commentsActions").after(`<div id="commentsNotifications" style="clear:both" class="alert alert-success" role="alert">
                 Comments Saved!
             </div>`);

             setTimeout(function(){

              $("#commentsNotifications").remove();
             }, 1000)
          })
          .catch(function (err) {
            console.error("Webhook error:", err);
            $("#commentsNotifications").remove();
            $("#commentsActions").after(`<div id="commentsNotifications style="clear:both" class="clearfix alert alert-error" role="alert">
                 Error saving Comments!
             </div>`);
          });
  
        
      }
    });
  });
  
  function getHighlightedFileInfo() {
    return {
      FileName: $(".highlighted").data("filename"),
      ContractId: new URLSearchParams(window.location.search).get("id"),
      Folder:
        $("#SharePointPortalDocuments .subgrid").attr("data-folderpath").slice(1) +
        "/",
    };
  }