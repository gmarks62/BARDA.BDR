using System;
using System.Linq;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System.Text;
using System.Net;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace RRPV.Geocoding
{   
    [DataContract]
    public class GeocodingConfig
    {
        [DataMember(Name = "BingMapKey")]
        public string BingMapKey { get; set; }

        [DataMember(Name = "BingMapUri")]
        public string BingMapUri { get; set; }

        public GeocodingConfig() { }
    }


    public class GeocodingPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        public GeocodingPlugin(string unsecureConfig, string secureConfig)
        {
            _secureConfig = secureConfig;
            _unsecureConfig = unsecureConfig;
        }
        #endregion

        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracer = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);

            try
            {
                Entity entity = (Entity)context.InputParameters["Target"];
                Entity preimage = new Entity();

                var evGeocodeConfig = GetEnvironmentVariable(service, "rrpv_GeocodingConfig");
                //var evGeocodeErrorLogUrl = GetEnvironmentVariable(service, "rrpv_RRPVGeocodeErrorLogURL");

                tracer.Trace("Environment Variable: " + evGeocodeConfig);
                //tracer.Trace("Other Environment Variable: " + evGeocodeErrorLogUrl);

                GeocodingConfig envData = Deserialise<GeocodingConfig>(evGeocodeConfig);

                var BingMapKey = envData.BingMapKey;
                var BingMapUri = envData.BingMapUri;

                if (context.Stage == (int)PluginStages.PreOperation && (context.MessageName == "Create" || context.MessageName == "Update"))
                {
                    var street1 = "";
                    var city = "";
                    var state = "";
                    var postalCode = "";
                    var country = "";
                    var rrpv_override = false;
                    var errorMessage = "";

                    if (context.MessageName == "Update")
                    {
                        preimage = (from x in context.PreEntityImages
                                    select x.Value).FirstOrDefault();
                    }

                    //rrpv_geocodeoverride
                    if (entity.Contains("rrpv_geocodeoverride"))
                    {
                        rrpv_override = entity.GetAttributeValue<bool>("rrpv_geocodeoverride");
                    }
                    else
                    {
                        rrpv_override = preimage.GetAttributeValue<bool>("rrpv_geocodeoverride");
                    }

                    if (rrpv_override == false)
                    {
                        //street 1
                        if (entity.Contains("address1_line1"))
                        {
                            street1 = entity.GetAttributeValue<string>("address1_line1");
                        }
                        else
                        {
                            street1 = preimage.GetAttributeValue<string>("address1_line1");
                        }

                        //city
                        if (entity.Contains("address1_city"))
                        {
                            city = entity.GetAttributeValue<string>("address1_city");
                        }
                        else
                        {
                            city = preimage.GetAttributeValue<string>("address1_city");
                        }

                        //state
                        if (entity.Contains("address1_stateorprovince"))
                        {
                            state = entity.GetAttributeValue<string>("address1_stateorprovince");
                        }
                        else
                        {
                            state = preimage.GetAttributeValue<string>("address1_stateorprovince");
                        }

                        //postal code
                        if (entity.Contains("address1_postalcode"))
                        {
                            postalCode = entity.GetAttributeValue<string>("address1_postalcode");
                        }
                        else
                        {
                            postalCode = preimage.GetAttributeValue<string>("address1_postalcode");
                        }

                        //country
                        if (entity.Contains("address1_country"))
                        {
                            country = entity.GetAttributeValue<string>("address1_country");
                        }
                        else
                        {
                            country = preimage.GetAttributeValue<string>("address1_country");
                        }

                        if (string.IsNullOrEmpty(country) || string.IsNullOrEmpty(state))
                        {
                            entity.Attributes["address1_longitude"] = null;
                            entity.Attributes["address1_latitude"] = null;
                            entity.Attributes["rrpv_geocodestatus"] = "State and Country are required as a minimum to generate a Latitude and Longitude";
                        }
                        else
                        {
                            string fullAddress = string.Format("{0} {1} {2} {3} {4}", street1, city, state, postalCode, country);

                            if (!string.IsNullOrEmpty(fullAddress.Trim()))
                            {
                                var results = getLatLong(BingMapUri, fullAddress, BingMapKey);
                                tracer.Trace(results);
                                if (results.Contains("ERROR:"))
                                {
                                    errorMessage = results;
                                }
                                else
                                {

                                    tracer.Trace("Bing Map API Call Result: " + results);

                                    var jsonResults = Deserialise<Response>(results);
                                    tracer.Trace("Completed JSON Deserialization");

                                    if (jsonResults != null)
                                    {
                                        tracer.Trace("inside jsonResults");

                                        var bingMapResults = jsonResults?.ResourceSets?.FirstOrDefault()?.Resources?.FirstOrDefault();

                                        if (bingMapResults != null)
                                        {
                                            var Resource = ((RRPV.Geocoding.Location)bingMapResults);
                                            var Coordinates = Resource?.GeocodePoints?.FirstOrDefault()?.Coordinates;

                                            if (Coordinates != null)
                                            {
                                                double dblLong = 0.0;
                                                double dblLat = 0.0;

                                                dblLong = double.Parse(Coordinates[0].ToString(), System.Globalization.CultureInfo.InvariantCulture);
                                                dblLat = double.Parse(Coordinates[1].ToString(), System.Globalization.CultureInfo.InvariantCulture);

                                                entity.Attributes["address1_longitude"] = dblLong;
                                                entity.Attributes["address1_latitude"] = dblLat;

                                                if (Resource.Address != null)
                                                {
                                                    entity.Attributes["address1_line1"] = Resource.Address.AddressLine;
                                                    entity.Attributes["address1_city"] = Resource.Address.Locality;
                                                    entity.Attributes["address1_stateorprovince"] = Resource.Address.AdminDistrict;
                                                    entity.Attributes["address1_postalcode"] = Resource.Address.PostalCode;
                                                    entity.Attributes["address1_country"] = Resource.Address.CountryRegion;
                                                    entity.Attributes["address1_county"] = Resource.Address.AdminDistrict2;
                                                    entity.Attributes["rrpv_geocodestatus"] = "Confidence: " + Resource.Confidence;
                                                    entity.Attributes["rrpv_geocodedate"] = DateTime.Now;
                                                }
                                            }
                                            else//no coordinates
                                            {
                                                tracer.Trace("exit number 1");
                                                entity.Attributes["address1_longitude"] = null;
                                                entity.Attributes["address1_latitude"] = null;
                                                entity.Attributes["rrpv_geocodestatus"] = "No address to generate a Latitude and Longitude";
                                            }
                                        }
                                        else//no resources
                                        {
                                            tracer.Trace("exit number 2");
                                            entity.Attributes["address1_longitude"] = null;
                                            entity.Attributes["address1_latitude"] = null;
                                            entity.Attributes["rrpv_geocodestatus"] = "No address to generate a Latitude and Longitude";
                                        }
                                    }
                                }


                                if (!string.IsNullOrEmpty(errorMessage))
                                {
                                    tracer.Trace("Writing inner error message from Exception");

                                    Entity errorLog = new Entity("rrpv_errorlog");
                                    errorLog["rrpv_name"] = "RRPV.Geocoding Plugin Exception";
                                    errorLog["rrpv_message"] = errorMessage;

                                    switch (entity.LogicalName)
                                    {
                                        case "account":
                                            errorLog["rrpv_organization"] = entity.ToEntityReference();
                                            break;

                                        case "contact":
                                            errorLog["rrpv_contactid"] = entity.ToEntityReference();
                                            break;

                                        case "rrpv_portalsubmission":
                                            errorLog["rrpv_portalsubmissionid"] = entity.ToEntityReference();
                                            break;

                                        case "rrpv_submission":
                                            errorLog["rrpv_submissionid"] = entity.ToEntityReference();
                                            break;
                                    }

                                    service.Create(errorLog);
                                    /*
                                    var errorLogId = logError(evGeocodeErrorLogUrl, entity.Id.ToString(), entity.LogicalName, errorMessage);
                                    tracer.Trace(errorLogId);
                                    */
                                    tracer.Trace("exit number 3");
                                    
                                    entity.Attributes["address1_longitude"] = null;
                                    entity.Attributes["address1_latitude"] = null;
                                    entity.Attributes["rrpv_geocodestatus"] = errorMessage;
                                    
                                    tracer.Trace("Writing inner error completed from Exception");
                                }                                  
                            }//no address
                            else
                            {
                                tracer.Trace("exit number 4");
                                entity.Attributes["address1_longitude"] = null;
                                entity.Attributes["address1_latitude"] = null;
                                entity.Attributes["rrpv_geocodestatus"] = "No address to generate a Latitude and Longitude";
                            }
                        }
                    }//override?
                    else
                    {
                        entity.Attributes["rrpv_geocodestatus"] = "Geocode overridden";
                    }
                }
            }
            catch(Exception ex)
            {
                tracer.Trace("Writing outer error message from Exception");

                throw new InvalidPluginExecutionException(ex.Message);
            }
        }

        private string GetEnvironmentVariable(IOrganizationService service, string envVariableName)
        {
            string fetchXml = string.Empty;
            EntityCollection result = null;
            string envVariableValue = string.Empty;

            fetchXml = String.Format(@"<fetch version=""1.0"" output-format=""xml-platform"" mapping=""logical"" distinct=""false"">
            <entity name=""environmentvariablevalue"">
            <attribute name=""environmentvariablevalueid"" />
            <attribute name=""value"" />
            <link-entity name=""environmentvariabledefinition"" from=""environmentvariabledefinitionid"" to=""environmentvariabledefinitionid"" link-type=""inner"">
                <attribute name=""displayname"" />
                <filter type=""and"">
                <condition attribute=""schemaname"" operator=""eq"" value=""{0}"" />
                </filter>
            </link-entity>
            </entity>
            </fetch>", envVariableName);

            result = service.RetrieveMultiple(new FetchExpression(fetchXml));

            if (result != null && result.Entities.Count > 0)
            {
                envVariableValue = result.Entities[0].GetAttributeValue<string>("value");
            }

            return envVariableValue;
        }

        private string getLatLong(string uri, string address, string mapKey)
        {
            try
            {
                string mapUri = string.Format("{0}?q={1}&key={2}", uri, address, mapKey);
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(mapUri);

                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                using (Stream stream = response.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream))
                {
                    return reader.ReadToEnd();
                }
            }
            catch(Exception ex)
            {
                return "ERROR: " + ex.Message;
            }
        }

        /*
        private string logError(string uri, string recordId, string recordType, string errorMessage)
        {
            try
            {
                var request = HttpWebRequest.Create(uri);

                var postData = "{" + string.Format("\"Record Id\":\"{0}\",\"Record Type\":\"{1}\",\"Error Message\":\"{2}\"",
                                                recordId, recordType, errorMessage) + "}";
                var data = Encoding.ASCII.GetBytes(postData);

                request.Method = "POST";
                request.ContentType = "application/json";
                request.ContentLength = data.Length;

                using (var stream = request.GetRequestStream())
                {
                    stream.Write(data, 0, data.Length);
                }

                var response = (HttpWebResponse)request.GetResponse();

                var responseString = new StreamReader(response.GetResponseStream()).ReadToEnd();

                return responseString;
            }
            catch (Exception ex)
            {
                return "ERROR: " + ex.Message;
            }
        }
        */

        public T Deserialise<T>(string json)
        {
            DataContractJsonSerializer deserializer = new DataContractJsonSerializer(typeof(T));
            using (MemoryStream stream = new MemoryStream(Encoding.Unicode.GetBytes(json)))
            {
                T result = (T)deserializer.ReadObject(stream);
                return result;
            }
        }

        public enum PluginStages
        {
            PreValidation = 10,
            PreOperation = 20,
            MainOperation = 30,
            PostOperation = 40
        }
    }
}
