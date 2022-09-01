$(document).ready(function () {

    // Select the target node.

    $("#SharePointPortalDocuments").find(".add-folder").hide();
    $("#UpdateButton").hide();
 

    var target = document.querySelector('.sharepoint-loading')

 

    // Create an observer instance.

    var observer = new MutationObserver(function (mutations) {

       

        //Remove the delete button and since that was the only option, delete the full action dropdown

        var index = $(".delete-link").closest("td").index();

        $(".delete-link").closest("td").each(function () {

            $(this).remove()

        });

        $('div.sharepoint-grid.subgrid').find("table thead th:eq(2)").remove()

 

        //Remove the "New folder" button when at root

        if($('div.sharepoint-grid.subgrid').attr("data-folderpath") == undefined || $('div.sharepoint-grid.subgrid').attr("data-folderpath") == '')

        {

            $("#SharePointPortalDocuments").find(".add-folder").hide();

            $("#SharePointPortalDocuments").find(".add-file").hide();

        }

        else

           {

               $("#SharePointPortalDocuments").find(".add-folder").show();

               $("#SharePointPortalDocuments").find(".add-file").show();

           }

$(".sp-item[data-foldername='\"/\"']").find(".sharepoint-custom-underline").html("<span>Up to All Folders</span>")

    });

 

    // Pass in the target node, as well as the observer options.

    observer.observe(target, {

        attributes: true,

        childList: true,

        characterData: true

    });

    // 2954 - Save submitted by info

    debugger;

    // Inject functionality to preserve uploader info

    if ($(".btn-primary[title='Add files']")){

        $(".btn-primary[title='Add files']").on("click", function(){GetSelectedFile();})

    }

    function GetSelectedFile() {

            debugger;

            if ($("input[name='file']")) {

                var fileNumber = $("input[name='file']")[0].files.length;

                var fileList = [];

                for(var i = 0; i < fileNumber; i++)
                {
                    fileList.push($("input[name='file']")[0].files[i].name);
                }

                var value = $("input[name='file']").val() === "" ? "Undefined" : $("input[name='file']").val();

                var sourceinfo = "";

                var entityName = "";

                var entityId = "";

                var folderName = "";

                if (value.indexOf("\\") != -1) {

                    value = value.substring(value.lastIndexOf("\\") + 1);

                    if ($("p.form-control-static-addfile.destination-folder")){

                        folderName = $("p.form-control-static-addfile.destination-folder").text();

                        folderName = folderName.replace("/","");

                    }

                    if ($("div.form-horizontal.add-file")){

                    sourceinfo = $("div.form-horizontal.add-file").attr("data-target");

                    if (sourceinfo != "") {

                            var sourceParsed = JSON.parse(sourceinfo);

                            entityName = sourceParsed.LogicalName;

                            entityId = sourceParsed.Id;

                        }

                    }

                }

 

                //alert("Input found with value: " + value);

                //alert("Source Info -   Entity: " + entityName + " Id: " + entityId + " Folder: " + folderName);

                var uploaderName = '{{user.fullname}}';

                var flowUrl = "{{settings['FLOW/DocumentLogCreateEntry']}}";

                //alert("Uploader: "+ uploaderName + " flow: " + flowUrl);

                var payload = {};

                payload["entityname"] = entityName;

                payload["entityid"] = entityId;

                payload["folder"] = folderName;

                payload["uploadedby"] = uploaderName;

                for(var i = 0; i < fileNumber; i++)
                {

                    payload["filename"] = fileList[i];

                    LaunchWebhook(flowUrl,payload,true);
                }

              }

        }

    function LaunchWebhook(url, data, runasync) {

        debugger;

        var req = new XMLHttpRequest();

        req.open("POST", url, runasync);

        req.setRequestHeader("OData-MaxVersion", "4.0");

        req.setRequestHeader("OData-Version", "4.0");

        req.setRequestHeader("Accept", "application/json");

        req.setRequestHeader("Content-Type", "application/json; charset=utf-8");

        req.onreadystatechange = function () {

            if (this.readyState === 4) {

                req.onreadystatechange = null;

                if (this.status === 200 || this.status === 204) {

                    // NOTHING returned

                    console.log("Flow called successfully");

                }

                else {

                    var result = JSON.parse(this.response);

                    console.log("Flow FAILED!!");

                    console.log(this.statusText + result.error.message);

                }

            }

        };

        req.send(JSON.stringify(data));

    }

 

    // end 2954

    // 3254

    if ($("input[name='overwrite']:checked").attr("checked")){

        $("input[name='overwrite']:checked").attr("checked",false);

    }

    $("input[name='overwrite']").hide();

    $("input[name='overwrite']").parent().hide();

    // end 3254

});