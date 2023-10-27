// Reverse engineered 
// 10-25-2023

using BingMapsRESTToolkit;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;
using System.Runtime.CompilerServices;
using System.ServiceModel;
using System.Text;
using System.Threading.Tasks;

 

namespace Geospatial
{
    public class GeocodeLocation : CodeActivity
    {
        [Input("Bing Maps API Key")]
        [RequiredArgument]
        public InArgument<string> ApiKey
        {
            get;
            set;
        }

 

        [Default("High")]
        [Input("Set Confidence Level")]
        public InArgument<string> ConfidenceLevel
        {
            get;
            set;
        }

 

        [Output("Geocode Reference Output")]
        [ReferenceTarget("avtex_geocode")]
        public OutArgument<EntityReference> GeocodeReference
        {
            get;
            set;
        }

 

        [Output("Location Reference Output")]
        [ReferenceTarget("avtex_location")]
        public OutArgument<EntityReference> LocationReference
        {
            get;
            set;
        }

 

        [Input("Override Attribute Name")]
        public InArgument<string> OverrideToggle
        {
            get;
            set;
        }

 

        [Input("Search Field Name")]
        [RequiredArgument]
        public InArgument<string> SearchField
        {
            get;
            set;
        }

 

        [Default("Not Available")]
        [Input("Entity UI Status Message Field")]
        public InArgument<string> StatusMsg
        {
            get;
            set;
        }

 

        private string statusReturnField
        {
            get;
            set;
        }

 

        public GeocodeLocation()
        {
        }

 

        private Guid CreateGeocodeRecord(string query, Location location, Entity parent, IOrganizationService service, ITracingService trace)
        {
            Guid guid;
            try
            {
                Entity entity = new Entity("avtex_geocode");
                entity["avtex_query"] = query;
                entity["avtex_queryreturntype"] = location.EntityType;
                entity["avtex_name"] = location.Name;
                entity["avtex_confidence"] = location.Confidence;
                entity["avtex_addressline"] = location.Address.AddressLine;
                entity["avtex_admindistrict"] = location.Address.AdminDistrict;
                entity["avtex_admindistrict2"] = location.Address.AdminDistrict2;
                entity["avtex_countryregion"] = location.Address.CountryRegion;
                entity["avtex_countryregioniso2"] = location.Address.CountryRegionIso2;
                entity["avtex_formattedaddress"] = location.Address.FormattedAddress;
                entity["avtex_landmark"] = location.Address.Landmark;
                entity["avtex_locality"] = location.Address.Locality;
                entity["avtex_neighborhood"] = location.Address.Neighborhood;
                entity["avtex_postalcode"] = location.Address.PostalCode;
                entity["avtex_latitude"] = location.Point.Coordinates[0].ToString();
                entity["avtex_longitude"] = location.Point.Coordinates[1].ToString();
                entity["avtex_boundingbox"] = string.Join<double>(",", location.BoundingBox);
                trace.Trace(string.Concat("parent.LogicalName -", parent.LogicalName), Array.Empty<object>());
                if ((parent.LogicalName == "contact" ? true : parent.LogicalName == "account"))
                {
                    entity["avtex_customerid"] = new EntityReference(parent.LogicalName, parent.Id);
                }
                entity["avtex_geocodedate"] = DateTime.Now;
                entity["avtex_geocodestatusmsg"] = string.Format("{0} geocoded on {1}.", entity["avtex_name"], DateTime.Now);
                Guid guid1 = service.Create(entity);
                string str = string.Format("{0}: Geocode {1} created.", "Message", guid1.ToString());
                trace.Trace(str, Array.Empty<object>());
                guid = guid1;
            }
            catch (FaultException<OrganizationServiceFault> faultException1)
            {
                FaultException<OrganizationServiceFault> faultException = faultException1;
                trace.Trace(faultException.Message, Array.Empty<object>());
                throw new InvalidPluginExecutionException(faultException.Message);
            }
            return guid;
        }

 

        private Guid CreateLocationRecord(Entity entity, EntityReference geocode, IOrganizationService service, ITracingService trace)
        {
            Guid guid;
            try
            {
                trace.Trace("Creating location...", Array.Empty<object>());
                Entity entity1 = new Entity("avtex_location");
                entity1["avtex_geocodeid"] = geocode;
                string logicalName = entity.LogicalName;
                Guid id = entity.Id;
                entity1["avtex_name"] = string.Concat(logicalName, "-", id.ToString());
                entity1["avtex_statusmsg"] = string.Format(string.Concat("{0}: Location {1} created on ", DateTime.Now), "Message", entity1["avtex_name"]);
                Guid guid1 = service.Create(entity1);
                trace.Trace(string.Concat("Location - ", guid1.ToString(), " created."), Array.Empty<object>());
                string str = string.Format("{0}: Location {1} created.", "Message", guid1.ToString());
                trace.Trace(str, Array.Empty<object>());
                guid = guid1;
            }
            catch (FaultException<OrganizationServiceFault> faultException1)
            {
                FaultException<OrganizationServiceFault> faultException = faultException1;
                trace.Trace(faultException.Message, Array.Empty<object>());
                throw new InvalidPluginExecutionException(faultException.Message);
            }
            return guid;
        }

 

        protected override void Execute(CodeActivityContext context)
        {
            IWorkflowContext extension = context.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory organizationServiceFactory = context.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService organizationService = organizationServiceFactory.CreateOrganizationService(new Guid?(extension.InitiatingUserId)) ?? organizationServiceFactory.CreateOrganizationService(null);
            ITracingService tracingService = context.GetExtension<ITracingService>();
            tracingService.Trace("AssemblyVersion 1.6.*", Array.Empty<object>());
            bool flag = false;
            bool flag1 = true;
            bool flag2 = true;
            string str = "";
            string str1 = "";
            ColumnSet columnSet = new ColumnSet();
            tracingService.Trace("Getting input arguments...", Array.Empty<object>());
            string str2 = this.ApiKey.Get<string>(context).ToString();
            string str3 = this.ConfidenceLevel.Get<string>(context).ToString();
            columnSet.AddColumn(this.OverrideToggle.Get<string>(context));
            str1 = this.SearchField.Get<string>(context);
            columnSet.AddColumn(str1);
            if (this.StatusMsg.Get<string>(context).Length > 0)
            {
                string str4 = this.StatusMsg.Get<string>(context).ToString();
                if (str4 == null)
                {
                    throw new ArgumentNullException("StatusMsg", "Input parameter StatusMsg cannot be null.");
                }
                this.statusReturnField = str4;
            }
            try
            {
                Guid primaryEntityId = extension.PrimaryEntityId;
                string primaryEntityName = extension.PrimaryEntityName;
                tracingService.Trace(primaryEntityName, Array.Empty<object>());
                Entity entityReference = organizationService.Retrieve(primaryEntityName, primaryEntityId, columnSet);
                if (!flag)
                {
                    StringBuilder stringBuilder = new StringBuilder();
                    string attributeValue = entityReference.GetAttributeValue<string>(str1);
                    if (attributeValue == null)
                    {
                        throw new InvalidPluginExecutionException("Query field is empty.");
                    }
                    stringBuilder.Append(attributeValue);
                    if (!(flag2 & flag1))
                    {
                        str = string.Format("{0}: {1}", "Error", "Invalid geocode query or Bing Map API key passed to workflow.");
                        this.returnWithStatus(entityReference, str, organizationService, tracingService);
                    }
                    else
                    {
                        tracingService.Trace(string.Concat("geoCodeQuery: ", stringBuilder.ToString()), Array.Empty<object>());
                        Location resourcesFromRequest = (Location)this.GetResourcesFromRequest(new GeocodeRequest()
                        {
                            BingMapsKey = str2,
                            Query = stringBuilder.ToString()
                        })[0];
                        if (resourcesFromRequest != null)
                        {
                            tracingService.Trace("Location returned:", Array.Empty<object>());
                            tracingService.Trace(resourcesFromRequest.Name, Array.Empty<object>());
                            tracingService.Trace(resourcesFromRequest.Address.AddressLine, Array.Empty<object>());
                            tracingService.Trace(resourcesFromRequest.Address.AdminDistrict, Array.Empty<object>());
                            tracingService.Trace(resourcesFromRequest.Address.AdminDistrict2, Array.Empty<object>());
                            tracingService.Trace(resourcesFromRequest.Address.CountryRegion, Array.Empty<object>());
                            tracingService.Trace(resourcesFromRequest.Address.CountryRegionIso2, Array.Empty<object>());
                            tracingService.Trace(resourcesFromRequest.Address.FormattedAddress, Array.Empty<object>());
                            tracingService.Trace(resourcesFromRequest.Address.Landmark, Array.Empty<object>());
                            tracingService.Trace(resourcesFromRequest.Address.Locality, Array.Empty<object>());
                            tracingService.Trace(resourcesFromRequest.Address.Neighborhood, Array.Empty<object>());
                            tracingService.Trace(resourcesFromRequest.Address.PostalCode, Array.Empty<object>());
                            tracingService.Trace(resourcesFromRequest.Confidence, Array.Empty<object>());
                            tracingService.Trace(resourcesFromRequest.EntityType, Array.Empty<object>());
                        }
                        if (resourcesFromRequest.Confidence != str3)
                        {
                            str = string.Format("{0}: {1}", "Alert", "Confidence Level NOT matched. Returned with no geocode created.");
                            this.returnWithStatus(entityReference, str, organizationService, tracingService);
                        }
                        else
                        {
                            Guid guid = this.Geocode(entityReference, stringBuilder.ToString(), resourcesFromRequest, organizationService, tracingService);
                            entityReference["avtex_geocodeid"] = new EntityReference("avtex_geocode", guid);
                            this.GeocodeReference.Set(context, new EntityReference("avtex_geocode", guid));
                            this.LocationReference.Set(context, new EntityReference("avtex_location", entityReference.Id));
                            str = string.Format("{0}: {1}", "Message", "Geocoding successful.");
                            entityReference[this.statusReturnField] = str;
                            organizationService.Update(entityReference);
                        }
                    }
                }
                else
                {
                    str = string.Format("{0}: {1} ", "Message", string.Concat("Geocoding override is set to YES. No geocode record was created for this ", entityReference.LogicalName, "."));
                    this.returnWithStatus(entityReference, str, organizationService, tracingService);
                }
            }
            catch (FaultException<OrganizationServiceFault> faultException1)
            {
                FaultException<OrganizationServiceFault> faultException = faultException1;
                tracingService.Trace(faultException.Message, Array.Empty<object>());
                throw new InvalidPluginExecutionException(faultException.Detail.Message);
            }
        }

 

        private Guid Geocode(Entity entity, string query, Location location, IOrganizationService service, ITracingService trace)
        {
            Guid guid;
            try
            {
                trace.Trace("Creating geocode record...", Array.Empty<object>());
                Guid guid1 = this.CreateGeocodeRecord(query, location, entity, service, trace);
                string str = string.Format("{0}: {1}", "Message", "Geocode record created.");
                trace.Trace(str, Array.Empty<object>());
                guid = guid1;
            }
            catch (FaultException<OrganizationServiceFault> faultException1)
            {
                FaultException<OrganizationServiceFault> faultException = faultException1;
                trace.Trace(faultException.Message, Array.Empty<object>());
                throw new InvalidPluginExecutionException(faultException.Message);
            }
            return guid;
        }

 

        private Resource[] GetResourcesFromRequest(BaseRestRequest rest_request)
        {
            TaskAwaiter<Response> awaiter = ServiceManager.GetResponseAsync(rest_request).GetAwaiter();
            Response result = awaiter.GetResult();
            if ((result == null || result.ResourceSets == null || result.ResourceSets.Length == 0 || result.ResourceSets[0].Resources == null ? true : result.ResourceSets[0].Resources.Length == 0))
            {
                throw new Exception("No results found.");
            }
            return result.ResourceSets[0].Resources;
        }

 

        private void returnWithStatus(Entity entity, string msg, IOrganizationService service, ITracingService trace)
        {
            trace.Trace(msg, Array.Empty<object>());
            try
            {
                entity[this.statusReturnField] = msg;
                service.Update(entity);
            }
            catch (FaultException<OrganizationServiceFault> faultException)
            {
                trace.Trace(msg, Array.Empty<object>());
                throw new InvalidPluginExecutionException(msg);
            }
        }
    }
}

has context menu