if (typeof Avtex == "undefined") {
    Avtex = {};
}

Avtex.EntityLauncher = {

    onLoad: function () {

        $(".ms-crm-Setting-ContextHeader-Title").text('Data Maintenance' || "Entity Launcher");
        $(".navigationsubtitle").text("Select which Record Type you want to view.");
        this.getEntitiesMetadata();
       
    },

    /**
    * @function getEntitiesMetadata
    * @description retrieves the metadata for the Data Maintenance entities 
    *    For more info on Xrm.WebApi.retrieveMultipleRecords, see:
    *    https://docs.microsoft.com/en-us/dynamics365/customer-engagement/developer/clientapi/reference/xrm-webapi/retrievemultiplerecords    
    *    For more info on Web Api queries, see:
    *    https://docs.microsoft.com/en-us/dynamics365/customer-engagement/developer/webapi/query-data-web-api
    *    For more info on retrieving Entity Metadata, see:
    *    https://docs.microsoft.com/en-us/dynamics365/customer-engagement/developer/clientapi/reference/xrm-utility/getentitymetadata
    * @returns metadata array
    */
   
   getEntitiesMetadata: function (entityName) {        
        
        var currentViewId = null;
        //retrieve the data maintenance configuration entities
        var entitySet = "avtex_datamaintenanceconfiguration";
        var entityProps = ["avtex_name"];        
        var query = "?$select=" + entityProps.join(); 
        var entityName = "";
        
        Xrm.WebApi.retrieveMultipleRecords(entitySet, query).then(
            function success(rmResult) {
               return rmResult; 
            },
            function (error) {
                //console.log(error.message);
            }
                                                        
            
        ).then(
            function(result){

                var deferreds = [];
                var datas = [];
                for (var i = 0; i < result.entities.length; i++) {
                   // console.log(result.entities[i]);
                    entityName = result.entities[i].avtex_name;
                    //retrieve the entity metadata for the data maintenance configuration entities
                    entityProps =["LogicalName", "DisplayName", "IconMediumName", "Description", "ObjectTypeCode", "IsCustomEntity","PrimaryImageAttribute"];
                    deferreds.push(Xrm.Utility.getEntityMetadata(entityName,entityProps).then(
                        function success(getResult) {
                            //console.log("Retrieved values: Name: " +getResult.DisplayName );
                            var data = {
                                entityname: getResult.LogicalName,
                                displayName: getResult.DisplayName || "",
                                icon: (getResult.IconVectorName ?  "../../" + getResult.IconVectorName : (getResult.IsCustomEntity == true ? "/_imgs/ico_16_customEntity.gif" : "/_imgs/ico_16_" + getResult.ObjectTypeCode.toString() + ".gif")),
                                description: getResult.Description || "",
                                objectTypeCode:getResult.ObjectTypeCode,
                                defaultViewId: currentViewId
                            }
                            datas.push(data);
                            
                        },
                        function (error) {
                           // console.log(error.message);
                            // handle error conditions
                        }
                    ));                      
                } 
                Promise.all(deferreds).then(function(){
                    datas.sort(function(a, b){
                        var nameA = a.displayName.toUpperCase();
                        var nameB = b.displayName.toUpperCase();
                        if(nameA < nameB)
                        {
                            return -1;
                         }
                        if(nameA > nameB)
                         {
                            return 1;
                         }   
                        
                            return 0
                    })

                    datas.forEach(data => {
                        var tile = Avtex.EntityLauncher.createTile(data);                            
                    });
                })
                /* $.when.apply($, deferreds).done(function(result){
                    debugger;
                    //Sort datas
                    datas.sort(function(a, b){
                        var nameA = a.displayName;
                        var nameB = a.displayName;
                        if(nameA < nameB)
                        {
                            return -1;
                         }
                        if(nameA > nameB)
                         {
                            return 1;
                         }   
                        
                            return 0
                    })

                    datas.forEach(data => {
                        var tile = Avtex.EntityLauncher.createTile(data);                            
                    });
                }) */
            }
        )    
    },
    
    createTile: function (data) {
        var tbody2 = $("#wf_table");
        var rowCount = 2;
        var rowCountMax = 2;
        var currentRow = document.createElement("tr");
    
        var globalContext = Xrm.Utility.getGlobalContext();
                var appUrl = globalContext.getCurrentAppUrl();
                var element = document.createElement("td");
                var table = document.createElement("table");
                table.setAttribute("tabindex", "0");
                table.setAttribute("style", "cursor: hand;");
                table.setAttribute("width", "100%");
                table.setAttribute("cellspacing", "0");
                table.setAttribute("cellpadding", "12");
               
                var tbody = document.createElement("tbody");
                var trow = document.createElement("tr");
                var td1 = document.createElement("td");
                
                td1.setAttribute("width", "48px");
                var a1 = document.createElement("a");
                a1.setAttribute("onclick", "return false;");                
                a1.setAttribute("href",appUrl +"&pagetype=entitylist&etn=" + data.entityname);
                var img1 = new Image();
                img1.onload = function () { };
                img1.onerror = function () { };
                img1.src = data.icon;
        
                a1.appendChild(img1);
                td1.appendChild(a1);
        
        
                var td2 = document.createElement("td");
                td2.setAttribute("style", "padding-left: 2px");
                var a2 = document.createElement("a");
                a2.setAttribute("class", "linktitle ms-crm-Link");
                a2.setAttribute("href", appUrl +"&pagetype=entitylist&etn=" + data.entityname);
                a2.target="_top";                
                a2.appendChild(document.createTextNode(data.displayName));
                var div2 = document.createElement("div");
                div2.setAttribute("class", "linkhelp");
                
               
                div2.appendChild(document.createTextNode(data.description));
                var a2_1 = document.createElement("a");                            
                a2_1.setAttribute("href", "#");
                a2_1.target="_top";
                div2.appendChild(a2_1);
                td2.appendChild(a2);
                td2.appendChild(div2);
        
        
                trow.appendChild(td1);
                trow.appendChild(td2);
                tbody.appendChild(trow);
                table.appendChild(tbody);
                element.appendChild(table);
                currentRow.appendChild(element);
                rowCount++;
                if (rowCount >= rowCountMax) {
                    tbody2.append(currentRow);
                    currentRow = document.createElement("tr");
                    rowCount = 0;
                }     
        
    }   
    
}