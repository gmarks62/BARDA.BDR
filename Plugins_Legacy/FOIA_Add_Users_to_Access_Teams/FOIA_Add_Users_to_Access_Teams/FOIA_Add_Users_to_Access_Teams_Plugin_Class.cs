using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Xml;

//#nullable disable
namespace FOIA_Add_Users_to_Access_Teams
{
    public class FOIA_Add_Users_to_Access_Teams_Plugin_Class : IPlugin
    {
        //private string _secureConfig = (string)null;
        //private string _unsecureConfig = (string)null;
        //private XmlDocument _pluginConfiguration;

        //public FOIA_Add_Users_to_Access_Teams_Plugin_Class(string unsecureConfig, string secureConfig)
        //{
            //this._secureConfig = secureConfig;
            //this._unsecureConfig = unsecureConfig;
        //}

        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracer = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);

            string flowName = "avtex_FOIAHTTPFlowtoAddUsersToAccessTeam";
            string requestUriString = "";

            //avtex_isvalidcocoruser on the related FOIA Request

            try
            {
                if (context.MessageName != "Associate" && context.MessageName != "Disassociate" || context.Stage != (int)PluginStages.PostOperation)
                    return;

                tracer.Trace("Started FOIA Add Users To Access Teams Operation: {0}", context.MessageName);

                if (context.InputParameters.Contains("Relationship"))
                {
                    Relationship relationShip = (Relationship)context.InputParameters["Relationship"];
                    EntityReference entityRelationShip = (EntityReference)context.InputParameters["Target"];

                    tracer.Trace("Relate to: {0}", entityRelationShip.LogicalName);

                    foreach (KeyValuePair<string, object> inputParameters in context.InputParameters)
                        tracer.Trace("{0}:{1}", new object[2] {inputParameters.Key,inputParameters.Value.ToString()});

                    tracer.Trace("Environment Variable Value: " + requestUriString);

                    if (entityRelationShip.LogicalName == "avtex_foiarequest" && context.InputParameters["Relationship"] is Relationship)
                    {
                        Boolean isFOIAUser = false;
                        string strUserName = null;

                        string schemaName = ((Relationship)context.InputParameters["Relationship"]).SchemaName;
                        tracer.Trace("Relationship Name: " + schemaName);

                        EntityReferenceCollection relatedentities = (EntityReferenceCollection)context.InputParameters["RelatedEntities"];

                        if (relatedentities.Count > 0)
                        {
                            foreach (EntityReference entityReference in relatedentities)
                            {
                                tracer.Trace("Testing Multiple");
                                tracer.Trace("Relates to: {0}", entityReference.LogicalName);
                            }

                            FilterExpression filter1 = new FilterExpression();

                            filter1.AddCondition("schemaname", ConditionOperator.Equal, flowName);
                            Entity envVariableDefinition = this.FetchMultipleRecords("environmentvariabledefinition", filter1, new ColumnSet("defaultvalue"), service).FirstOrDefault<Entity>();

                            if (envVariableDefinition != null)
                            {
                                FilterExpression filter2 = new FilterExpression();
                                filter2.AddCondition("environmentvariabledefinitionid", ConditionOperator.Equal, envVariableDefinition.Id);
                                Entity envVariableValue = this.FetchMultipleRecords("environmentvariablevalue", filter2, new ColumnSet("value"), service).FirstOrDefault<Entity>();

                                if (envVariableValue != null)
                                    requestUriString = envVariableValue.GetAttributeValue<string>("value");

                                if (string.IsNullOrEmpty(requestUriString))
                                    requestUriString = envVariableDefinition.GetAttributeValue<string>("defaultvalue");

                                tracer.Trace("Environment Variable Value: " + requestUriString);

                                foreach (EntityReference relatedEntity in relatedentities)                                    
                                {
                                    tracer.Trace("Relates to: {0}", relatedEntity.LogicalName);

                                    if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference && relatedEntity.LogicalName == "systemuser")
                                    {
                                        string strTargetID = "Target ID Value: " + entityRelationShip.Id.ToString();                                        
                                        tracer.Trace(strTargetID);                                                                                
                                        
                                        string strRelatesToID = "Relates To ID Value: " + relatedEntity.Id.ToString(); 
                                        
                                        tracer.Trace(strRelatesToID);

                                        if (!string.IsNullOrEmpty(requestUriString))
                                        {
                                            tracer.Trace("Testing User to be enabled and FOIA or System Admin");

                                            if (relatedEntity.LogicalName == "systemuser" && (relationShip.SchemaName == "avtex_foiarequest_NN_systemuser_COR" || relationShip.SchemaName == "avtex_foiarequest_NN_systemuser_CO"))
                                            {
                                                //tracer.Trace("Related Entity Name: {0}", relatedEntity.Name);
                                                tracer.Trace("Related Entity Id: {0}", relatedEntity.Id);
                                                tracer.Trace("Related Entity LogicalName: {0}", relatedEntity.LogicalName);

                                                tracer.Trace("Querying for the System User");
                                                ConditionExpression condition1 = new ConditionExpression();
                                                condition1.AttributeName = "systemuserid";
                                                condition1.Operator = ConditionOperator.Equal;
                                                condition1.Values.Add(relatedEntity.Id);

                                                FilterExpression sysUserFilter = new FilterExpression();
                                                sysUserFilter.Conditions.Add(condition1);

                                                QueryExpression qry1 = new QueryExpression("systemuser");
                                                qry1.ColumnSet = new ColumnSet(true);
                                                qry1.Criteria.AddFilter(sysUserFilter);
                                                EntityCollection result1 = service.RetrieveMultiple(qry1);

                                                if (result1.Entities != null)
                                                {
                                                    if (result1.Entities.Count > 0)
                                                    {
                                                        tracer.Trace("System User Found");
                                                        Entity sysUser = result1.Entities[0];
                                                        var isDisabled = sysUser.GetAttributeValue<bool>("isdisabled");                                                        

                                                        tracer.Trace("User IsDisabled: {0}", isDisabled);

                                                        if (isDisabled == false)
                                                        {
                                                            tracer.Trace("User is Enabled");

                                                            tracer.Trace("Tracking User's Roles");

                                                            strUserName = sysUser.GetAttributeValue<string>("fullname");

                                                            tracer.Trace("Attempting to add user: {0}", strUserName);

                                                            ConditionExpression sysUserRoleCondition = new ConditionExpression();
                                                            sysUserRoleCondition.AttributeName = "systemuserid";
                                                            sysUserRoleCondition.Operator = ConditionOperator.Equal;
                                                            sysUserRoleCondition.Values.Add(relatedEntity.Id);

                                                            FilterExpression sysUserRolesFilter = new FilterExpression();
                                                            sysUserRolesFilter.Conditions.Add(sysUserRoleCondition);

                                                            QueryExpression userRolesQry = new QueryExpression("systemuserroles");
                                                            userRolesQry.Criteria.AddCondition(sysUserRoleCondition);
                                                            userRolesQry.ColumnSet = new ColumnSet(true);
                                                            EntityCollection userRolesResult = service.RetrieveMultiple(userRolesQry);

                                                            isFOIAUser = false;

                                                            if (userRolesResult.Entities != null)
                                                            {
                                                                if (userRolesResult.Entities.Count > 0)
                                                                {
                                                                    tracer.Trace("User Roles Found: {0}", userRolesResult.Entities.Count);

                                                                    foreach (Entity sysUserRole in userRolesResult.Entities)
                                                                    {
                                                                        var roleId = sysUserRole.GetAttributeValue<Guid>("roleid");

                                                                        tracer.Trace("---- User Role: {0} and role id: {1}", sysUserRole.Id, roleId);                                                                        

                                                                        ConditionExpression roleNameCondition = new ConditionExpression();
                                                                        roleNameCondition.AttributeName = "roleid";
                                                                        roleNameCondition.Operator = ConditionOperator.Equal;
                                                                        roleNameCondition.Values.Add(roleId);

                                                                        FilterExpression roleNameFilter = new FilterExpression();
                                                                        roleNameFilter.Conditions.Add(roleNameCondition);

                                                                        QueryExpression roleNameQuery = new QueryExpression("role");
                                                                        roleNameQuery.ColumnSet = new ColumnSet(true);
                                                                        roleNameQuery.Criteria.AddCondition(roleNameCondition);
                                                                        EntityCollection roleNameResult = service.RetrieveMultiple(roleNameQuery);

                                                                        if (roleNameResult.Entities != null)
                                                                        {
                                                                            if (roleNameResult.Entities.Count > 0)
                                                                            {
                                                                                Entity secRole = roleNameResult.Entities[0];
                                                                                var roleName = secRole.GetAttributeValue<string>("name");

                                                                                tracer.Trace("---- ----Role Name: {0}", roleName);

                                                                                if (roleName.StartsWith("BARDA FOIA") || roleName.ToLower() == "system administrator")
                                                                                {
                                                                                    isFOIAUser = true;
                                                                                    break;
                                                                                }
                                                                            }
                                                                            else
                                                                            {
                                                                                tracer.Trace("No User Role Name Found");
                                                                            }
                                                                        }
                                                                        else
                                                                        {
                                                                            tracer.Trace("User Role Name is NULL");
                                                                        }
                                                                    }
                                                                }
                                                                else
                                                                {
                                                                    tracer.Trace("No User Roles Found");
                                                                }
                                                            }
                                                            else
                                                            {
                                                                tracer.Trace("User Roles are null");
                                                            }

                                                            if (isFOIAUser == false)
                                                            {
                                                                tracer.Trace("Will disallow because not FOIA User");
                                                            }
                                                        }
                                                        else
                                                        {
                                                            tracer.Trace("Will disallow because not endabled User");
                                                        }
                                                    }
                                                }
                                            }

                                            if (isFOIAUser)
                                            {
                                                string[] jsonParameters = new string[4];
                                                Guid id = entityRelationShip.Id;
                                                Guid avtex_foiarequestid = id;

                                                jsonParameters[0] = id.ToString();
                                                id = relatedEntity.Id;

                                                jsonParameters[1] = id.ToString();
                                                jsonParameters[2] = schemaName;
                                                jsonParameters[3] = context.MessageName;

                                                string s = "{" + string.Format("\"foiaRequest\":\"{0}\",\"systemUser\":\"{1}\",\"relationshipName\":\"{2}\",\"action\":\"{3}\"", jsonParameters) + "}";
                                                tracer.Trace(s);

                                                HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(requestUriString);
                                                httpWebRequest.Method = "POST";
                                                httpWebRequest.ContentType = "application/json";
                                                httpWebRequest.ContentLength = (long)s.Length;
                                                httpWebRequest.UserAgent = "Mozilla/5.0 (compatible; MSIE 9.0; Windows NT 6.1; WOW64; Trident/5.0)";
                                                httpWebRequest.AllowAutoRedirect = false;

                                                Stream requestStream = httpWebRequest.GetRequestStream();
                                                byte[] bytes = Encoding.UTF8.GetBytes(s);
                                                requestStream.Write(bytes, 0, bytes.Length);
                                                requestStream.Close();
                                                WebResponse response = httpWebRequest.GetResponse();
                                                response.Close();
                                            }
                                            else
                                            {
                                                tracer.Trace("User is not a FOIA User - notifying end user");
                                                throw new InvalidPluginExecutionException(OperationStatus.Canceled, @"The User you are trying to add to this FOIA Request ("+strUserName+") does not have an active license to BDR.\r\nIf you feel you are receiving message is in error, Please contact the BDR Help Desk. bdr_admin_inbox@hhs.gov");
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException(ex.Message);
            }
        }

        public static string GetConfigDataString(XmlDocument doc, string label)
        {
            return FOIA_Add_Users_to_Access_Teams_Plugin_Class.GetValueNode(doc, label);
        }

        private static string GetValueNode(XmlDocument doc, string key)
        {
            XmlNode xmlNode = doc.SelectSingleNode(string.Format("Settings/setting[@name='{0}']", (object)key));
            return xmlNode != null ? xmlNode.SelectSingleNode("value").InnerText : string.Empty;
        }

        public List<Entity> FetchMultipleRecords(
          string entityName,
          FilterExpression filter,
          ColumnSet columnset,
          IOrganizationService crmService)
        {
            List<Entity> entityList = new List<Entity>();
            if (!string.IsNullOrEmpty(entityName))
                entityList = ((IEnumerable<Entity>)((RetrieveMultipleResponse)crmService.Execute((OrganizationRequest)new RetrieveMultipleRequest()
                {
                    Query = (QueryBase)new QueryExpression()
                    {
                        EntityName = entityName,
                        ColumnSet = columnset,
                        Criteria = filter,
                        NoLock = true
                    }
                })).EntityCollection.Entities).ToList<Entity>();
            return entityList;
        }

        public enum PluginStages
        {
            PreValidation = 10, // 0x0000000A
            PreOperation = 20, // 0x00000014
            MainOperation = 30, // 0x0000001E
            PostOperation = 40, // 0x00000028
        }
    }
}
