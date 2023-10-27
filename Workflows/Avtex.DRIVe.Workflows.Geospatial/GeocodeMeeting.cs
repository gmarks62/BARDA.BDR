// Reverse engineered
// 10/25/2023

[6:26 PM] v-Antonio Lozada

using BingMapsRESTToolkit;

using Microsoft.Xrm.Sdk;

using Microsoft.Xrm.Sdk.Query;

using Microsoft.Xrm.Sdk.Workflow;

using System;

using System.Activities;

using System.Globalization;

using System.Runtime.CompilerServices;

using System.ServiceModel;

using System.Text;

using System.Threading.Tasks;

 

namespace Geospatial

{

    public class GeocodeMeeting : CodeActivity

    {

        [Input("Bing Maps API Key")]

        [RequiredArgument]

        public InArgument<string> BingMapsAPIKey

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

 

        [Default("address1_line1,address1_city,address1_stateorprovince,address1_postalcode")]

        [Input("Address Search Fields")]

        [RequiredArgument]

        public InArgument<string> EntityAddressSearchFields

        {

            get;

            set;

        }

 

        [Default("address1_latitude")]

        [Input("Entity Latitude Column")]

        [RequiredArgument]

        public InArgument<string> EntityLatitudeColumn

        {

            get;

            set;

        }

 

        [Default("address1_longitude")]

        [Input("Entity Longitude Column")]

        [RequiredArgument]

        public InArgument<string> EntityLongitudeColumn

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

 

        private bool returnOrThrow

        {

            get;

            set;

        }

 

        [Default("Not Available")]

        [Input("Status Return Field")]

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

 

        public GeocodeMeeting()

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

                trace.Trace(string.Concat("CreateGeocodeRecord", faultException.Message), Array.Empty<object>());

                throw new InvalidPluginExecutionException(string.Concat("CreateGeocodeRecord", faultException.Message));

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

                trace.Trace(string.Concat("CreateLocationRecord: ", faultException.Message), Array.Empty<object>());

                throw new InvalidPluginExecutionException(string.Concat("CreateLocationRecord: ", faultException.Message));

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

            this.returnOrThrow = false;

            bool flag = true;

            bool flag1 = true;

            string str = "";

            ColumnSet columnSet = new ColumnSet();

            tracingService.Trace("Getting input arguments...", Array.Empty<object>());

            string str1 = this.BingMapsAPIKey.Get<string>(context).ToString();

            string str2 = this.ConfidenceLevel.Get<string>(context).ToString();

            string str3 = this.OverrideToggle.Get<string>(context);

            columnSet.AddColumn(str3);

            if (this.StatusMsg.Get<string>(context).Length > 0)

            {

                this.statusReturnField = this.StatusMsg.Get<string>(context).ToString();

                this.returnOrThrow = true;

            }

            char[] chrArray = new char[] { ',' };

            string[] strArrays = this.EntityAddressSearchFields.Get<string>(context).ToString().Split(chrArray);

            string[] strArrays1 = strArrays;

            for (int i = 0; i < (int)strArrays1.Length; i++)

            {

                columnSet.AddColumn(strArrays1[i].ToLower());

            }

            flag1 = !string.IsNullOrEmpty(this.EntityAddressSearchFields.Get<string>(context).ToString());

            string coordinates = this.EntityLatitudeColumn.Get<string>(context).ToString();

            string coordinates1 = this.EntityLongitudeColumn.Get<string>(context).ToString();

            try

            {

                Guid primaryEntityId = extension.PrimaryEntityId;

                string primaryEntityName = extension.PrimaryEntityName;

                tracingService.Trace(primaryEntityName, Array.Empty<object>());

                Entity addressLine = organizationService.Retrieve(primaryEntityName, primaryEntityId, columnSet);

                if (!addressLine.GetAttributeValue<bool>(str3))

                {

                    StringBuilder stringBuilder = new StringBuilder();

                    if (!flag)

                    {

                        str = "Error: Invalid search fields passed to workflow. Please check workflow process configuration and validate the properties used by this activity.";

                        this.returnWithStatus(addressLine, str, organizationService, tracingService);

                    }

                    else

                    {

                        tracingService.Trace(string.Concat("EntityAddressSearchFields: ", this.EntityAddressSearchFields.Get<string>(context).ToString()), Array.Empty<object>());

                        string[] strArrays2 = strArrays;

                        for (int j = 0; j < (int)strArrays2.Length; j++)

                        {

                            string str4 = strArrays2[j];

                            if (!string.IsNullOrEmpty(addressLine.GetAttributeValue<string>(str4)))

                            {

                                stringBuilder.Append(string.Concat(addressLine.GetAttributeValue<string>(str4), " "));

                            }

                        }

                    }

                    if (string.IsNullOrEmpty(stringBuilder.ToString()))

                    {

                        str = string.Format("{0}: {1}", "Geocoding bypassed", "No address information available.");

                        this.returnWithStatus(addressLine, str, organizationService, tracingService);

                    }

                    else

                    {

                        tracingService.Trace(string.Concat("geoCodeQuery: ", stringBuilder.ToString()), Array.Empty<object>());

                        Location resourcesFromRequest = (Location)this.GetResourcesFromRequest(new GeocodeRequest()

                        {

                            BingMapsKey = str1,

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

                        if (resourcesFromRequest.Confidence != str2)

                        {

                            str = string.Format("{0}: {1}", "Alert", string.Concat("Geocoding failed with [", resourcesFromRequest.Confidence, "] confidence. Please correct or override."));

                            this.returnWithStatus(addressLine, str, organizationService, tracingService);

                        }

                        else

                        {

                            tracingService.Trace("Geocoding entity...", Array.Empty<object>());

                            addressLine[coordinates] = resourcesFromRequest.Point.Coordinates[0];

                            addressLine[coordinates1] = resourcesFromRequest.Point.Coordinates[1];

                            tracingService.Trace("Entity record geocoded.", Array.Empty<object>());

                            tracingService.Trace("Cleansing entity address fields...", Array.Empty<object>());

                            tracingService.Trace("avtex_street1", Array.Empty<object>());

                            addressLine["avtex_street1"] = resourcesFromRequest.Address.AddressLine;

                            tracingService.Trace("avtex_city", Array.Empty<object>());

                            addressLine["avtex_city"] = resourcesFromRequest.Address.Locality;

                            tracingService.Trace("avtex_stateorprovince", Array.Empty<object>());

                            addressLine["avtex_stateorprovince"] = resourcesFromRequest.Address.AdminDistrict;

                            tracingService.Trace("avtex_PostalCode", Array.Empty<object>());

                            addressLine["avtex_postalcode"] = resourcesFromRequest.Address.PostalCode;

                            tracingService.Trace("avtex_country", Array.Empty<object>());

                            addressLine["avtex_country"] = resourcesFromRequest.Address.CountryRegion;

                            tracingService.Trace("Cleansing entity address fields completed.", Array.Empty<object>());

                            tracingService.Trace("Creating geocode record...", Array.Empty<object>());

                            Guid guid = this.CreateGeocodeRecord(stringBuilder.ToString(), resourcesFromRequest, addressLine, organizationService, tracingService);

                            this.GeocodeReference.Set(context, new EntityReference("avtex_geocode", guid));

                            tracingService.Trace("Geocode record created.", Array.Empty<object>());

                            EntityReference entityReference = new EntityReference("avtex_geocode", guid);

                            Guid guid1 = this.CreateLocationRecord(addressLine, entityReference, organizationService, tracingService);

                            this.LocationReference.Set(context, new EntityReference("avtex_location", guid1));

                            tracingService.Trace(string.Concat("Location - ", guid1.ToString(), " created."), Array.Empty<object>());

                            DateTime now = DateTime.Now;

                            CultureInfo cultureInfo = new CultureInfo("en-US");

                            str = string.Format("{0} on {1}", "Address geocoded", now.ToString(cultureInfo));

                            this.returnWithStatus(addressLine, str, organizationService, tracingService);

                        }

                    }

                }

                else

                {

                    str = string.Format("{0}: {1} ", "Message", "Geocoding override is set to YES. No geocode record was created.");

                    if (this.returnOrThrow)

                    {

                        this.returnWithStatus(addressLine, str, organizationService, tracingService);

                    }

                    tracingService.Trace(str, Array.Empty<object>());

                }

            }

            catch (FaultException<OrganizationServiceFault> faultException1)

            {

                FaultException<OrganizationServiceFault> faultException = faultException1;

                tracingService.Trace(string.Concat("Execute: ", faultException.Message), Array.Empty<object>());

                throw new InvalidPluginExecutionException(string.Concat("Execute: ", faultException.Detail.Message));

            }

        }

 

        private Guid GeocodeLocation(Entity entity, string query, Location location, IOrganizationService service, ITracingService trace)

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

                trace.Trace(string.Concat("GeocodeLocation: ", faultException.Message), Array.Empty<object>());

                throw new InvalidPluginExecutionException(string.Concat("GeocodeLocation: ", faultException.Message));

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

            trace.Trace(string.Concat("returnWithStatus: ", msg), Array.Empty<object>());

            try

            {

                entity[this.statusReturnField] = msg;

                service.Update(entity);

            }

            catch (FaultException<OrganizationServiceFault> faultException1)

            {

                FaultException<OrganizationServiceFault> faultException = faultException1;

                trace.Trace(string.Concat("returnWithStatus: ", msg), Array.Empty<object>());

                throw new InvalidPluginExecutionException(string.Concat("returnWithStatus: ", faultException.Detail.Message));

            }

        }

    }

}