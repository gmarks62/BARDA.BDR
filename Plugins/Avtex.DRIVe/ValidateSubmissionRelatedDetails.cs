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
    /*
     * This plugin checks if the related primary Contact and Organization have all of the necessary supporting details.
     * Each time a Submission is saved, the related Contact and Organization should each be verified.
     * If all necessary information is present, the "Contact Required Fields Status" and "Org Required Fields Status"
     *  fields will each be set to true (respectively)
     */

    public class RequiredField
    {
        public enum SupportedFieldTypes
        {
            StringField,   // Length > 0
            LookupField,   // Not null
            TripleBooleanField, // Not "N/A" (721380000)
        }
        public string LogicalName;
        public SupportedFieldTypes FieldType;
    }
    public class ValidateSubmissionRelatedDetails : IPlugin
    {
        public List<RequiredField> ContactRequiredFields = new List<RequiredField>
        {
            new RequiredField { LogicalName = "lastname",           FieldType = RequiredField.SupportedFieldTypes.StringField },
            new RequiredField { LogicalName = "firstname",          FieldType = RequiredField.SupportedFieldTypes.StringField },
            new RequiredField { LogicalName = "emailaddress1",      FieldType = RequiredField.SupportedFieldTypes.StringField },
            new RequiredField { LogicalName = "jobtitle",           FieldType = RequiredField.SupportedFieldTypes.StringField },
            new RequiredField { LogicalName = "avtex_contacttype",  FieldType = RequiredField.SupportedFieldTypes.LookupField },
            new RequiredField { LogicalName = "avtex_uscitizen",    FieldType = RequiredField.SupportedFieldTypes.TripleBooleanField },
        };

        public List<RequiredField> OrganizationRequiredFields = new List<RequiredField>
        {
            new RequiredField { LogicalName = "name",                                   FieldType = RequiredField.SupportedFieldTypes.StringField },
            new RequiredField { LogicalName = "address1_line1",                         FieldType = RequiredField.SupportedFieldTypes.StringField },
            new RequiredField { LogicalName = "address1_city",                          FieldType = RequiredField.SupportedFieldTypes.StringField },
            new RequiredField { LogicalName = "address1_stateorprovince",               FieldType = RequiredField.SupportedFieldTypes.StringField },
            new RequiredField { LogicalName = "address1_postalcode",                    FieldType = RequiredField.SupportedFieldTypes.StringField },
            new RequiredField { LogicalName = "address1_country",                       FieldType = RequiredField.SupportedFieldTypes.StringField },
            new RequiredField { LogicalName = "avtex_organizationlegaltype",            FieldType = RequiredField.SupportedFieldTypes.LookupField },
            new RequiredField { LogicalName = "avtex_numberofemployees",                FieldType = RequiredField.SupportedFieldTypes.LookupField },
            new RequiredField { LogicalName = "avtex_annualrevenue",                    FieldType = RequiredField.SupportedFieldTypes.LookupField },
            new RequiredField { LogicalName = "avtex_minorityownedbusiness",            FieldType = RequiredField.SupportedFieldTypes.LookupField },
            new RequiredField { LogicalName = "avtex_veteranownedbusiness",             FieldType = RequiredField.SupportedFieldTypes.TripleBooleanField},
            new RequiredField { LogicalName = "avtex_womanownedbusiness",               FieldType = RequiredField.SupportedFieldTypes.LookupField},
            new RequiredField { LogicalName = "avtex_othersocioeconomicstatus",         FieldType = RequiredField.SupportedFieldTypes.LookupField},
            new RequiredField { LogicalName = "avtex_existingfederalfundingid",         FieldType = RequiredField.SupportedFieldTypes.LookupField},
        };

        public void Execute(IServiceProvider serviceProvider)
        {
            var tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity entity)
            {
                tracingService.Trace($"Begin Execution");

                if(context.Depth > 1)
                {
                    tracingService.Trace($"Depth is {context.Depth}. exiting");
                    return;
                }

                tracingService.Trace($"Depth: {context.Depth}");
                if(entity.LogicalName != "avtex_submission")
                {
                    tracingService.Trace($"Entity must be 'avtex_submission'");
                    return;
                }

                var preImage = (context.PreEntityImages != null && context.PreEntityImages.Contains("preimage")) ? context.PreEntityImages["preimage"] : null;

                if (preImage == null)
                {
                    tracingService.Trace($"Error: Cannot find pre-image");
                    return;
                }

                if (!preImage.Contains("av_submissionprimarycontact"))
                {
                    tracingService.Trace($"Error: Cannot find 'Submission Primary Contact' in pre-image");
                    return;
                }

                if (!preImage.Contains("avtex_organizationid"))
                {
                    tracingService.Trace($"Error: Cannot find 'Organization Id' field");
                    return;
                }

                var contactId = ((EntityReference)preImage["av_submissionprimarycontact"]).Id;
                var organizationId = ((EntityReference)preImage["avtex_organizationid"]).Id;

                var contactRecord = GetContactRecord(contactId, service);
                var organizationRecord = GetOrganizationRecord(organizationId, service);

                var isContactValid = IsRecordValid(contactRecord, ContactRequiredFields, tracingService);
                var isOrganizationValid = IsRecordValid(organizationRecord, OrganizationRequiredFields, tracingService);

                var updatedSubmission = new Entity("avtex_submission", entity.Id);
                updatedSubmission["avtex_contactrequiredfieldsstatus"] = isContactValid;
                updatedSubmission["avtex_orgrequiredfieldsstatus"] = isOrganizationValid;
                service.Update(updatedSubmission);

                tracingService.Trace($"end plugin execution");
            }
        }


        public Entity GetContactRecord(Guid contactId, IOrganizationService svc)
        {
            var columnSet = GetEntityColumnSet(ContactRequiredFields);
            return svc.Retrieve("contact", contactId, columnSet);
        }

        public Entity GetOrganizationRecord(Guid organizationId, IOrganizationService svc)
        {
            var columnSet = GetEntityColumnSet(OrganizationRequiredFields);
            return svc.Retrieve("account", organizationId, columnSet);
        }

        public bool IsRecordValid(Entity record, List<RequiredField> requiredFields, ITracingService tracingService)
        {
            tracingService.Trace($"IsRecordValid: {record.LogicalName} ({record.Id})");
            foreach(var field in requiredFields)
            {
                if (!IsFieldValid(record, field, tracingService))
                {
                    return false;
                }
            }
            return true;
        }

        public bool IsFieldValid(Entity record, RequiredField field, ITracingService tracingService)
        {
            tracingService.Trace($"IsFieldValid: {field.LogicalName} ({field.FieldType})");
            if(!record.Contains(field.LogicalName))
            {
                tracingService.Trace($"Record does not contain '{field.LogicalName}'");
                return false;
            }
            switch (field.FieldType)
            {
                case RequiredField.SupportedFieldTypes.StringField:
                    var stringValue = (string)record[field.LogicalName];
                    if (string.IsNullOrEmpty(stringValue))
                    {
                        tracingService.Trace($"String field is null or empty: '{(string)record[field.LogicalName]}'");
                        return false;
                    }
                    break;

                case RequiredField.SupportedFieldTypes.LookupField:
                    var lookupValue = (EntityReference)record[field.LogicalName];
                    if(lookupValue.Id == Guid.Empty)
                    {
                        return false;
                    }
                    break;

                case RequiredField.SupportedFieldTypes.TripleBooleanField:
                    var tripleBooleanValue = (OptionSetValue)record[field.LogicalName];
                    if(tripleBooleanValue.Value == 721380000)
                    {
                        tracingService.Trace($"Triple Boolean field is N/A");
                        return false;
                    }
                    break;

                default:
                    tracingService.Trace($"Unhandled Field Type: {field.FieldType}");
                    return false;
            }
            return true;
        }

        public ColumnSet GetEntityColumnSet(List<RequiredField> requiredFieldsList)
            => new ColumnSet(requiredFieldsList?.Select(x => x?.LogicalName)?.ToArray());
    }
}
