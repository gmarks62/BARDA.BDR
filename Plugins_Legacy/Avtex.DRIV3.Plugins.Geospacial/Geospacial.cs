// Reverse engineered
// 10/25/2023


using BingMapsRESTToolkit;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.ServiceModel;
using System.Text;
using System.Threading.Tasks;

 

namespace Plugins.Geospatial
{
    public class Geospatial : PluginBase
    {
        public Geospatial(string unsecure, string secure) : base(typeof(Geospatial))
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

 

        private void DeleteGeocode(Entity entity, IOrganizationService service, ITracingService trace)
        {
            Guid id = entity.Id;
            trace.Trace(string.Concat("DeleteGeocode: Entity - ", id.ToString()), Array.Empty<object>());
            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = "avtex_geocode",
                ColumnSet = new ColumnSet(new string[] { "avtex_customerid" })
            };
            FilterExpression filterExpression = new FilterExpression();
            DataCollection<ConditionExpression> conditions = filterExpression.Conditions;
            ConditionExpression conditionExpression = new ConditionExpression()
            {
                AttributeName = "avtex_customerid",
                Operator = ConditionOperator.Equal
            };
            conditionExpression.Values.Add(entity.Id);
            conditions.Add(conditionExpression);
            queryExpression.Criteria = filterExpression;
            foreach (Entity entity1 in service.RetrieveMultiple(queryExpression).Entities)
            {
                id = entity1.Id;
                trace.Trace(string.Concat("DeleteGeocode: ", id.ToString()), Array.Empty<object>());
                service.Delete(entity1.LogicalName, entity1.Id);
            }
        }

 

        protected override void ExecuteCrmPlugin(PluginBase.LocalPluginContext localContext)
        {
            if (localContext == null)
            {
                throw new ArgumentNullException("localContext");
            }
            localContext.Trace("Geospatial: Begin ExecuteCrmPlugin. ");
            try
            {
                if (localContext.PluginExecutionContext.Depth == 1)
                {
                    if (localContext.PluginExecutionContext.InputParameters["Target"] is Entity)
                    {
                        Guid primaryEntityId = localContext.PluginExecutionContext.PrimaryEntityId;
                        string primaryEntityName = localContext.PluginExecutionContext.PrimaryEntityName;
                        localContext.Trace(primaryEntityName);
                        ColumnSet columnSet = new ColumnSet(new string[] { "address1_line1", "address1_line2", "address1_city", "address1_stateorprovince", "address1_postalcode", "address1_country", "avtex_locationoverride" });
                        Entity coordinates = localContext.OrganizationService.Retrieve(primaryEntityName, primaryEntityId, columnSet);
                        this.DeleteGeocode(coordinates, localContext.OrganizationService, localContext.TracingService);
                        if (!coordinates.GetAttributeValue<bool>("avtex_locationoverride"))
                        {
                            string str = "Av0d42P2cZVAERvyhOgvHmpt5VI1b0z7V8JBXzgCd0Q1FTsc0u7n58F7o3eUvIZn";
                            string str1 = "High";
                            StringBuilder stringBuilder = new StringBuilder();
                            localContext.Trace(string.Concat("geoCodeQuery: ", stringBuilder.ToString()));
                            if (coordinates.Contains("address1_line1"))
                            {
                                stringBuilder.Append(string.Concat(coordinates.GetAttributeValue<string>("address1_line1"), " "));
                            }
                            if (coordinates.Contains("address1_line2"))
                            {
                                stringBuilder.Append(string.Concat(coordinates.GetAttributeValue<string>("address1_line2"), " "));
                            }
                            if (coordinates.Contains("address1_city"))
                            {
                                stringBuilder.Append(string.Concat(coordinates.GetAttributeValue<string>("address1_city"), " "));
                            }
                            if (coordinates.Contains("address1_stateorprovince"))
                            {
                                stringBuilder.Append(string.Concat(coordinates.GetAttributeValue<string>("address1_stateorprovince"), " "));
                            }
                            if (coordinates.Contains("address1_postalcode"))
                            {
                                stringBuilder.Append(string.Concat(coordinates.GetAttributeValue<string>("address1_postalcode"), " "));
                            }
                            if (coordinates.Contains("address1_country"))
                            {
                                stringBuilder.Append(string.Concat(coordinates.GetAttributeValue<string>("address1_country"), " "));
                            }
                            if (string.IsNullOrEmpty(stringBuilder.ToString()))
                            {
                                string str2 = string.Format("{0}: {1}", "Geocoding bypassed", "No address information available.");
                                coordinates["address1_latitude"] = "";
                                coordinates["address1_longitude"] = "";
                                this.returnWithStatus(coordinates, str2, localContext.OrganizationService, localContext.TracingService);
                            }
                            else
                            {
                                localContext.Trace(string.Concat("geoCodeQuery: ", stringBuilder.ToString()));
                                Location resourcesFromRequest = (Location)this.GetResourcesFromRequest(new GeocodeRequest()
                                {
                                    BingMapsKey = str,
                                    Query = stringBuilder.ToString()
                                })[0];
                                if (resourcesFromRequest != null)
                                {
                                    localContext.Trace("Location returned:");
                                    localContext.Trace(resourcesFromRequest.Name);
                                    localContext.Trace(resourcesFromRequest.Address.AddressLine);
                                    localContext.Trace(resourcesFromRequest.Address.AdminDistrict);
                                    localContext.Trace(resourcesFromRequest.Address.AdminDistrict2);
                                    localContext.Trace(resourcesFromRequest.Address.CountryRegion);
                                    localContext.Trace(resourcesFromRequest.Address.CountryRegionIso2);
                                    localContext.Trace(resourcesFromRequest.Address.FormattedAddress);
                                    localContext.Trace(resourcesFromRequest.Address.Landmark);
                                    localContext.Trace(resourcesFromRequest.Address.Locality);
                                    localContext.Trace(resourcesFromRequest.Address.Neighborhood);
                                    localContext.Trace(resourcesFromRequest.Address.PostalCode);
                                    localContext.Trace(resourcesFromRequest.Confidence);
                                    localContext.Trace(resourcesFromRequest.EntityType);
                                }
                                if (resourcesFromRequest.Confidence != str1)
                                {
                                    string str3 = string.Format("{0}: {1}", "Alert", string.Concat("Geocoding failed with [", resourcesFromRequest.Confidence, "] confidence. Please correct or override."));
                                    coordinates["address1_latitude"] = "";
                                    coordinates["address1_longitude"] = "";
                                    this.returnWithStatus(coordinates, str3, localContext.OrganizationService, localContext.TracingService);
                                }
                                else
                                {
                                    localContext.Trace("Geocoding entity...");
                                    coordinates["address1_latitude"] = resourcesFromRequest.Point.Coordinates[0];
                                    coordinates["address1_longitude"] = resourcesFromRequest.Point.Coordinates[1];
                                    localContext.Trace("Geocode complete.");
                                    localContext.Trace("Cleansing entity address fields...");
                                    localContext.Trace("Address_Line1");
                                    coordinates["address1_line1"] = resourcesFromRequest.Address.AddressLine;
                                    localContext.Trace("Address_City");
                                    coordinates["address1_city"] = resourcesFromRequest.Address.Locality;
                                    localContext.Trace("Address_State");
                                    coordinates["address1_stateorprovince"] = resourcesFromRequest.Address.AdminDistrict;
                                    localContext.Trace("Address_PostalCode");
                                    coordinates["address1_postalcode"] = resourcesFromRequest.Address.PostalCode;
                                    localContext.Trace("Address_Country");
                                    coordinates["address1_country"] = resourcesFromRequest.Address.CountryRegion;
                                    localContext.Trace("Address_District");
                                    coordinates["address1_county"] = resourcesFromRequest.Address.AdminDistrict2;
                                    localContext.Trace("Cleansing entity address fields completed.");
                                    localContext.Trace("Creating geocode record...");
                                    Guid guid = this.CreateGeocodeRecord(stringBuilder.ToString(), resourcesFromRequest, coordinates, localContext.OrganizationService, localContext.TracingService);
                                    localContext.Trace("Geocode record created.");
                                    EntityReference entityReference = new EntityReference("avtex_geocode", guid);
                                    Guid guid1 = this.CreateLocationRecord(coordinates, entityReference, localContext.OrganizationService, localContext.TracingService);
                                    localContext.Trace(string.Concat("Location - ", guid1.ToString(), " created."));
                                    DateTime now = DateTime.Now;
                                    CultureInfo cultureInfo = new CultureInfo("en-US");
                                    string str4 = string.Format("{0} on {1}", "Address geocoded", now.ToString(cultureInfo));
                                    this.returnWithStatus(coordinates, str4, localContext.OrganizationService, localContext.TracingService);
                                }
                                return;
                            }
                        }
                        else
                        {
                            string str5 = string.Format("{0}: {1} ", "Geocoding bypassed", "Location override is set to YES.");
                            this.returnWithStatus(coordinates, str5, localContext.OrganizationService, localContext.TracingService);
                            localContext.Trace(str5);
                            return;
                        }
                    }
                }
            }
            catch (Exception exception1)
            {
                Exception exception = exception1;
                throw new InvalidPluginExecutionException(string.Concat(exception.Message, " Inner Exception: ", exception.InnerException));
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
                entity["avtex_statusmsg"] = msg;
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

has context menu
Compose