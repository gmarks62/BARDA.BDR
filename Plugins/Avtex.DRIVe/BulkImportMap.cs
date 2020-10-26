using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace Avtex.DRIVe
{
    public class BulkImportMap : IPlugin
    {
        public static List<ImportMap> ActivityImportMap = new List<ImportMap>
        {
            new LookupMap { TextField = "avtex_contacttypetext", LookupField = "avtex_contacttype", LookupEntity = "avtex_contacttype", LookupTextField = "avtex_name" },                                                       //Contact Type
            new LookupMap { TextField = "avtex_importreferralsourcetypetext", LookupField = "avtex_importreferralsourcetype", LookupEntity = "avtex_referralsourcetype", LookupTextField = "avtex_name" },                      //Referral Source Type
            //new LookupMap { TextField = "avtex_contactstatustext", LookupField = "avtex_contactstatus", LookupEntity = "avtex_reviewstatus", LookupTextField = "avtex_name" },                                                //Contact Status 
        };

        public static List<ImportMap> ContactMap = new List<ImportMap>
        {
            new LookupMap { TextField = "avtex_contacttypetext", LookupField = "avtex_contacttype", LookupEntity = "avtex_contacttype", LookupTextField = "avtex_name" },                                                       //Contact Type
            new LookupMap { TextField = "avtex_importreferralsourcetypetext", LookupField = "avtex_importreferralsourcetype", LookupEntity = "avtex_referralsourcetype", LookupTextField = "avtex_name" },                      //Referral Source Type
            new LookupMap { TextField = "avtex_organizationimportid", LookupField = "parentcustomerid", LookupEntity = "account", LookupTextField = "avtex_organizationimportid" },                      
            //new LookupMap { TextField = "avtex_meetingimportid", LookupField = "avtex_originalmeeting", LookupEntity = "appointment", LookupTextField = "avtex_meetingid" },                                                    //Origin Appointment for this contact
            //new LookupMap { TextField = "avtex_contactstatustext", LookupField = "avtex_contactstatus", LookupEntity = "avtex_reviewstatus", LookupTextField = "avtex_name" },                                                  //Contact Status 
        };

        public static List<ImportMap> OrganizationMap = new List<ImportMap>
        {
            //new LookupMap { TextField = "avtex_organizationstatustext", LookupField = "avtex_organizationstatus", LookupEntity = "avtex_reviewstatus", LookupTextField = "avtex_name" },                                        //Organization Status
            new LookupMap { TextField = "avtex_organizationtypetext", LookupField = "avtex_organizationtype", LookupEntity = "avtex_organizationtype", LookupTextField = "avtex_name" },                                        //Organization Type
            new LookupMap { TextField = "avtex_numberofemployeestext", LookupField = "avtex_numberofemployees", LookupEntity = "avtex_organizationsize", LookupTextField = "avtex_name" },                                      //Number of Employees
            new LookupMap { TextField = "avtex_minorityownedbusinesstext", LookupField = "avtex_minorityownedbusiness", LookupEntity = "avtex_minoritytype", LookupTextField = "avtex_name" },                                  //Minority Owned Business
            new LookupMap { TextField = "avtex_annualrevenuetext", LookupField = "avtex_annualrevenue", LookupEntity = "avtex_organizationrevenue", LookupTextField = "avtex_name" },                                           //Annual Revenue
            new LookupMap { TextField = "avtex_womanownedbusinesstext", LookupField = "avtex_womanownedbusiness", LookupEntity = "avtex_womanownedbusinesstype", LookupTextField = "avtex_name" },                              //Woman Owned Business
            new LookupMap { TextField = "avtex_veteranownedbusinesstext", LookupField = "avtex_veteranownedbusinesstypeid", LookupEntity = "avtex_veteranownedbusinesstype", LookupTextField = "avtex_name" },                              //Woman Owned Business
            new LookupMap { TextField = "avtex_othersocioeconomicstatustext", LookupField = "avtex_othersocioeconomicstatus", LookupEntity = "avtex_socioeconomicstatus", LookupTextField = "avtex_name" },                     //Other Socio-Economic Status
            new DelimiterMap { TextField = "avtex_importemaildomains", ChildEntity = "avtex_organizationemailaddress", ChildTextField = "avtex_name", ChildParentLookup = "avtex_organization", Delimiter = new [] {";"} },     //Email domains provided on import, e.g. "a.com;b.com"
            new DelimiterMap { TextField = "avtex_importaliases", ChildEntity = "avtex_organizationalias", ChildTextField = "avtex_name", ChildParentLookup = "avtex_organization", Delimiter = new [] {";"} }                  //Aliases provided on import, e.g. "Contoso;Contoso Inc"
        };

        public static List<ImportMap> OrgToOrgMap = new List<ImportMap>
        {
            new LookupMap { TextField = "avtex_organizationsourceid", LookupField = "avtex_organizationsource", LookupEntity = "account", LookupTextField = "avtex_organizationimportid" },                                     //Source Organization
            new LookupMap { TextField = "avtex_organizationtargetid", LookupField = "avtex_organizationtarget", LookupEntity = "account", LookupTextField = "avtex_organizationimportid" },                                     //Target Organization
            new LookupMap { TextField = "avtex_organizationlinktypetext", LookupField = "avtex_organizationlinktype", LookupEntity = "avtex_organizationlinktype", LookupTextField = "avtex_name" },                            //Organization Link Type
        };

        public void Execute(IServiceProvider serviceProvider)
        {
            var tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService svc = serviceFactory.CreateOrganizationService(context.UserId);

            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
            {
                tracingService.Trace($"Begin Execution");
                var entity = (Entity)context.InputParameters["Target"];

                if(!entity.Contains("avtex_bulkimport"))
                {
                    tracingService.Trace($"Entity must contain avtex_bulkimport field. Exiting.");
                    return;
                }
                var bulkImport = (bool)entity["avtex_bulkimport"];
                if(!bulkImport)
                {
                    tracingService.Trace($"avtex_bulkimport is FALSE. Exiting.");
                    return;
                }

                switch (entity.LogicalName)
                {
                    case "account":
                        ProcessMap(svc, entity, OrganizationMap);
                        break;
                    case "contact":
                        ProcessMap(svc, entity, ContactMap);
                        break;
                    case "avtex_organizationtoorganization":
                        ProcessMap(svc, entity, OrgToOrgMap);
                        break;
                    case "avtex_activityimport":
                        ProcessMap(svc, entity, ActivityImportMap);
                        break;
                    default:
                        tracingService.Trace($"Unhandled entity '{entity.LogicalName}'.\n");
                        break;
                }
                svc.Update(entity);
            }
        }

        public void ProcessMap(IOrganizationService svc, Entity entity, List<ImportMap> entityMap)
        {
            foreach (var map in entityMap)
            {
                //if the record wasn't created with the text field in this map, skip it.
                if (!entity.Contains(map.TextField))
                {
                    continue;
                }

                if (map is LookupMap lookupMap)
                {
                    //if the lookup field for this map was set during creation, then skip it (don't overwrite)
                    if (entity.Contains(lookupMap.LookupField))
                    {
                        continue;
                    }
                    MapLookup(svc, entity, lookupMap);
                }
                else if (map is DelimiterMap delimiterMap)
                {
                    //entity[map.TextField] = "delimiterMap";//@TODO test this and confirm
                    CreateChildRecordsFromDelimiterMap(svc, entity, delimiterMap);
                }
                else
                {
                    //unhandled map type
                }
            }
        }

        public bool CreateChildRecordsFromDelimiterMap(IOrganizationService svc, Entity entity, DelimiterMap delimiterMap)
        {
            //needs to be tested
            var splitString = entity[delimiterMap.TextField].ToString().Split(delimiterMap.Delimiter, StringSplitOptions.RemoveEmptyEntries);

            foreach (var entryText in splitString)
            {
                var newChildRecord = new Entity(delimiterMap.ChildEntity);
                newChildRecord[delimiterMap.ChildTextField] = entryText;
                newChildRecord[delimiterMap.ChildParentLookup] = new EntityReference(entity.LogicalName, entity.Id);
                svc.Create(newChildRecord);
            }

            return false;
        }

        public bool MapLookup(IOrganizationService svc, Entity entity, LookupMap lookupMap)
        {
            var query = new QueryExpression
            {
                EntityName = lookupMap.LookupEntity,
                NoLock = true,
                ColumnSet = new ColumnSet(new[] { lookupMap.LookupTextField })
            };

            query.Criteria = new FilterExpression();
            query.Criteria.AddCondition(lookupMap.LookupTextField, ConditionOperator.Equal, entity[lookupMap.TextField]);

            var data = svc.RetrieveMultiple(query)?.Entities?.FirstOrDefault();
            if (data == null)
            {
                return false;
            }

            entity[lookupMap.LookupField] = new EntityReference(lookupMap.LookupEntity, data.Id);
            return true;
        }
    }

    //The import map allows a user to initially import a record against raw text fields.
    //This plugin maps the text field value to an associated lookup. This allows for lookup mapping to happen
    //after the import process completes. This ensures that records can be imported without fail, even if a matching lookup is not found
    public class ImportMap
    {
        public string TextField;            //The text field that the data is initially imported into

    }

    public class LookupMap : ImportMap
    {
        public string LookupField;          //The lookup field that the import should map to (if a match is found)
        public string LookupEntity;         //The related entity that needs to be mapped
        public string LookupTextField;      //The related entity primary field (usually "name" or "avtex_name")
    }

    public class DelimiterMap : ImportMap
    {
        public string[] Delimiter;          //The value that the input is separated by
        public string ChildEntity;          //The name of the child record that will be created
        public string ChildTextField;       //The field on the child record that will be populated (usually avtex_name)
        public string ChildParentLookup;    // the lookup field on the child that points to its parent -- e.g. the Alias has the avtex_organization field looking up to its parent Organization
    }
}
