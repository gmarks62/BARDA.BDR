using System;
using System.Linq;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System.Text;
using System.Net;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Xml;
using System.Collections.Generic;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;

namespace HHS.Geocoding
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

    /// <summary>
    /// GeocodingPlugin defined
    /// </summary>
    public class GeocodingPlugin : IPlugin
    {
        #region Secure/Unsecure Configuration Setup
        private string _secureConfig = null;
        private string _unsecureConfig = null;

        //configuration fields
        private string _configCity = null;
        private string _configCountry = null;
        private string _configCounty = null;
        private string _configLine1 = null;
        private string _configPostalCode = null;
        private string _configStateOrProvince = null;
        private string _configLatitude = null;
        private string _configLongitude = null;
        private string _configGeocodeDate = null;
        private string _configGeocodeOverride = null;
        private string _configGeocodeStatus = null;
        private string _configGeocodeConfig = null;
        private string _configRecordAutonumber = null;

        private string _configEventLogSchemaName = null;
        private string _configEventLogMessage = null;
        private string _configEventLogMessageRAW = null;
        private string _configEventLogSource = null;
        private string _configEventLogRelatedTableName = null;
        private string _configEventLogRelatedUniqueId = null;
        private string _configEventLogRelatedAutoNumber = null;

        private string _configEventLogTypeLookup = null;
        private string _configEventLogTypeChoice = null;
        private string _configEventLogTypeTable = null;
        private string _configEventLogTypeTablePrimary = null;

        private XmlDocument doc = null;
        //

        /// <summary>
        /// GeocodingPlugin
        ///     public constructor for plugin
        /// </summary>
        /// <param name="unsecureConfig"></param>
        /// <param name="secureConfig"></param>
        public GeocodingPlugin(string unsecureConfig, string secureConfig)
        {
            doc = new XmlDocument();
            _secureConfig = secureConfig;
            _unsecureConfig = unsecureConfig;

            doc.LoadXml(_unsecureConfig);

            _configCity = PluginConfiguration.GetConfigDataString(doc, "city");
            _configCountry = PluginConfiguration.GetConfigDataString(doc, "country");
            _configCounty = PluginConfiguration.GetConfigDataString(doc, "county");
            _configLine1 = PluginConfiguration.GetConfigDataString(doc, "line1");
            _configStateOrProvince = PluginConfiguration.GetConfigDataString(doc, "stateorprovince");
            _configPostalCode = PluginConfiguration.GetConfigDataString(doc, "postalcode");
            _configLatitude = PluginConfiguration.GetConfigDataString(doc, "latitude");
            _configLongitude = PluginConfiguration.GetConfigDataString(doc, "longitude");
            _configGeocodeDate = PluginConfiguration.GetConfigDataString(doc, "geocodedate");
            _configGeocodeStatus = PluginConfiguration.GetConfigDataString(doc, "geocodestatus");
            _configGeocodeConfig = PluginConfiguration.GetConfigDataString(doc, "GeocodingConfig");
            _configRecordAutonumber = PluginConfiguration.GetConfigDataString(doc, "RecordAutonumber");
            _configGeocodeOverride = PluginConfiguration.GetConfigDataString(doc, "geocodeoverride");

            _configEventLogSource = PluginConfiguration.GetConfigDataString(doc, "EventLogSource");
            _configEventLogRelatedTableName = PluginConfiguration.GetConfigDataString(doc, "EventLogRelatedTableName");
            _configEventLogRelatedUniqueId = PluginConfiguration.GetConfigDataString(doc, "EventLogRelatedUniqueId");
            _configEventLogRelatedAutoNumber = PluginConfiguration.GetConfigDataString(doc, "EventLogRelatedAutoNumber");
            _configEventLogSchemaName = PluginConfiguration.GetConfigDataString(doc, "EventLogSchemaName");
            _configEventLogMessage = PluginConfiguration.GetConfigDataString(doc, "EventLogMessage");
            _configEventLogMessageRAW = PluginConfiguration.GetConfigDataString(doc, "EventLogMessageRAW");

            _configEventLogTypeLookup = PluginConfiguration.GetConfigDataString(doc, "EventLogTypeLookup");
            _configEventLogTypeChoice = PluginConfiguration.GetConfigDataString(doc, "EventLogTypeChoice");
            _configEventLogTypeTable = PluginConfiguration.GetConfigDataString(doc, "EventLogTypeTable");
            _configEventLogTypeTablePrimary = PluginConfiguration.GetConfigDataString(doc, "EventLogTypeTablePrimary");

        }
        #endregion

        /// <summary>
        /// Execute
        ///     required function for d365 plugins
        /// </summary>
        /// <param name="serviceProvider"></param>
        /// <exception cref="InvalidPluginExecutionException"></exception>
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

                var evGeocodeConfig = GetEnvironmentVariable(service, _configGeocodeConfig);

                tracer.Trace("Environment Variable: " + evGeocodeConfig);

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
                    var geo_override = false;
                    var errorMessage = "";
                    var autoNumber = "";
                    var isCountryNorthAmerica = true;
                    var createdOn = DateTime.Now;

                    if (context.MessageName == "Update")
                    {
                        preimage = (from x in context.PreEntityImages
                                    select x.Value).FirstOrDefault();
                    }

                    //geocodeoverride
                    if (entity.Contains(_configGeocodeOverride))
                    {
                        geo_override = entity.GetAttributeValue<bool>(_configGeocodeOverride);
                    }
                    else
                    {
                        geo_override = preimage.GetAttributeValue<bool>(_configGeocodeOverride);
                    }

                    if (geo_override == false)
                    {
                        List<string> requiredFieldMissing = new List<string>();

                        //street 1
                        if (entity.Contains(_configLine1))
                        {
                            street1 = entity.GetAttributeValue<string>(_configLine1);
                        }
                        else
                        {
                            street1 = preimage.GetAttributeValue<string>(_configLine1);
                        }

                        if (string.IsNullOrEmpty(street1) && PluginConfiguration.isFieldRequired(doc, "line1"))
                        {
                            requiredFieldMissing.Add("line1");
                        }

                        //city
                        if (entity.Contains(_configCity))
                        {
                            city = entity.GetAttributeValue<string>(_configCity);
                        }
                        else
                        {
                            city = preimage.GetAttributeValue<string>(_configCity);
                        }

                        if (string.IsNullOrEmpty(city) && PluginConfiguration.isFieldRequired(doc, "city"))
                        {
                            requiredFieldMissing.Add("city");
                        }

                        //country
                        if (entity.Contains(_configCountry))
                        {
                            country = entity.GetAttributeValue<string>(_configCountry);
                        }
                        else
                        {
                            country = preimage.GetAttributeValue<string>(_configCountry);
                        }

                        if (!string.IsNullOrEmpty(country))
                            isCountryNorthAmerica = isThisCountryNorthAmerica(country);

                        if (string.IsNullOrEmpty(country) && PluginConfiguration.isFieldRequired(doc, "country"))
                        {
                            requiredFieldMissing.Add("country");
                        }

                        //state
                        if (entity.Contains(_configStateOrProvince))
                        {
                            state = entity.GetAttributeValue<string>(_configStateOrProvince);
                        }
                        else
                        {
                            state = preimage.GetAttributeValue<string>(_configStateOrProvince);
                        }

                        if (string.IsNullOrEmpty(state) && PluginConfiguration.isFieldRequired(doc, "stateorprovince"))
                        {
                            if (isCountryNorthAmerica)
                                requiredFieldMissing.Add("stateorprovince");
                        }

                        //postal code
                        if (entity.Contains(_configPostalCode))
                        {
                            postalCode = entity.GetAttributeValue<string>(_configPostalCode);
                        }
                        else
                        {
                            postalCode = preimage.GetAttributeValue<string>(_configPostalCode);
                        }

                        if (string.IsNullOrEmpty(postalCode) && PluginConfiguration.isFieldRequired(doc, "postalcode"))
                        {
                            requiredFieldMissing.Add("postalcode");
                        }

                        tracer.Trace("getting org record auto number");
                        //autonumber
                        if (entity.Contains(_configRecordAutonumber))
                        {
                            autoNumber = entity.GetAttributeValue<string>(_configRecordAutonumber);
                        }
                        else
                        {
                            autoNumber = preimage.GetAttributeValue<string>(_configRecordAutonumber);
                        }
                        tracer.Trace("org record auto number is {0}", autoNumber);

                        if (entity.Contains("createdon"))
                        {
                            createdOn = entity.GetAttributeValue<DateTime>("createdon");
                        }
                        else
                        {
                            if (preimage.Contains("createdon"))
                                createdOn = preimage.GetAttributeValue<DateTime>("createdon");
                        }

                        if (requiredFieldMissing.Count > 0)
                        {
                            string missing = "";
                            foreach (string s in requiredFieldMissing)
                                missing += string.Format("{0}, ", s);

                            if (missing.Length > 2)
                                missing = missing.Substring(0, missing.Length - 2);

                            entity.Attributes[_configLongitude] = null;
                            entity.Attributes[_configLatitude] = null;
                            entity.Attributes[_configGeocodeStatus] = "Required fields for geocoding are missing: " + missing;
                        }
                        else
                        {
                            string fullAddress = string.Format("{0} {1} {2} {3} {4}", street1, city, state, postalCode, country);

                            if (!string.IsNullOrEmpty(fullAddress.Trim()))
                            {
                                tracer.Trace("BING MAP API Call: {0}?q={1}&key={2}", BingMapUri, fullAddress, BingMapKey);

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
                                            var Resource = ((HHS.Geocoding.Location)bingMapResults);
                                            var Coordinates = Resource?.GeocodePoints?.FirstOrDefault()?.Coordinates;

                                            if (Coordinates != null)
                                            {
                                                double dblLat = Coordinates[0];
                                                double dblLong = Coordinates[1];
                                                
                                                entity.Attributes[_configLongitude] = dblLong;
                                                entity.Attributes[_configLatitude] = dblLat;

                                                if (Resource.Address != null)
                                                {
                                                    entity.Attributes[_configLine1] = Resource.Address.AddressLine;
                                                    entity.Attributes[_configCity] = Resource.Address.Locality;
                                                    entity.Attributes[_configStateOrProvince] = Resource.Address.AdminDistrict;
                                                    entity.Attributes[_configPostalCode] = Resource.Address.PostalCode;
                                                    entity.Attributes[_configCountry] = Resource.Address.CountryRegion;
                                                    entity.Attributes[_configCounty] = Resource.Address.AdminDistrict2;
                                                    entity.Attributes[_configGeocodeStatus] = "Confidence: " + Resource.Confidence;
                                                    entity.Attributes[_configGeocodeDate] = DateTime.Now;
                                                }
                                            }
                                            else//no coordinates
                                            {
                                                tracer.Trace("Exit: No Coordinates returned");
                                                entity.Attributes[_configLongitude] = null;
                                                entity.Attributes[_configLatitude] = null;
                                                entity.Attributes[_configGeocodeStatus] = "No address to generate a Latitude and Longitude";
                                                entity.Attributes[_configGeocodeDate] = null;
                                            }
                                        }
                                        else//no resources
                                        {
                                            tracer.Trace("Exit: No Resource returned");
                                            entity.Attributes[_configLongitude] = null;
                                            entity.Attributes[_configLatitude] = null;
                                            entity.Attributes[_configGeocodeStatus] = "No address to generate a Latitude and Longitude";
                                            entity.Attributes[_configGeocodeDate] = null;
                                        }
                                    }
                                }

                                /////////////////////////////////////////
                                /// Logging error here
                                if (!string.IsNullOrEmpty(errorMessage))
                                {
                                    tracer.Trace("Writing inner error message from Exception");
                                    Entity eventLog = new Entity(_configEventLogSchemaName);

                                    QueryExpression qryEventType = new QueryExpression(_configEventLogTypeTable);
                                    qryEventType.ColumnSet = new ColumnSet(true);
                                    qryEventType.Criteria = new FilterExpression(LogicalOperator.And)
                                    {
                                        Conditions =
                                        {
                                            new ConditionExpression(
                                                attributeName: _configEventLogTypeTablePrimary,
                                                conditionOperator: ConditionOperator.Equal,
                                                value: "Error")
                                        }
                                    };

                                    tracer.Trace("querying event type for 'Error'");
                                    EntityCollection collectedEventTypes = service.RetrieveMultiple(qryEventType);

                                    if (collectedEventTypes != null)
                                    {
                                        tracer.Trace("collection is not null");
                                        tracer.Trace("Entity Collection: {0}", collectedEventTypes.Entities.Count);
                                        if (collectedEventTypes.Entities.Count > 0)
                                        {
                                            tracer.Trace("count is greater than zero");
                                            Entity tmp = collectedEventTypes.Entities[0];
                                            tracer.Trace("tmp id = {0}", tmp.Id);
                                            eventLog[_configEventLogTypeLookup] = new EntityReference(_configEventLogTypeTable, tmp.Id); //_eventType;
                                        }
                                    }

                                    var _eventTypeValue = GetOptionsSetValueForLabel(service, _configEventLogSchemaName, _configEventLogTypeChoice, "Error");
                                    var _eventTypeText = GetOptionsSetTextForValue(service, _configEventLogSchemaName, _configEventLogTypeChoice, _eventTypeValue);

                                    OptionSetValue _eventType = new OptionSetValue(_eventTypeValue);                                    

                                    eventLog[_configEventLogMessage] = errorMessage;
                                    eventLog[_configEventLogMessageRAW] = errorMessage;
                                    eventLog[_configEventLogTypeChoice] = _eventType;
                                    
                                    eventLog[_configEventLogSource] = "HHS.Geocoding Plugin";
                                    eventLog[_configEventLogRelatedTableName] = entity.LogicalName;
                                    eventLog[_configEventLogRelatedUniqueId] = entity.Id.ToString();
                                    eventLog[_configEventLogRelatedAutoNumber] = autoNumber;
                                    //eventLog[_configEventLogName] = string.Format("{0} | {1} | {2}", _eventTypeText, autoNumber, createdOn.ToString("yyyyMMddmmss"));

                                    service.Create(eventLog);

                                    tracer.Trace("Logging error in Error Log table");

                                    entity.Attributes[_configLongitude] = null;
                                    entity.Attributes[_configLatitude] = null;
                                    entity.Attributes[_configGeocodeStatus] = errorMessage;
                                    entity.Attributes[_configGeocodeDate] = null;

                                    tracer.Trace("Writing inner error completed from Exception");
                                }
                                //////////////////////////////////////////
                                /// end logging error
                            }//no address
                            else
                            {
                                tracer.Trace("Exit: No Address given");
                                entity.Attributes[_configLongitude] = null;
                                entity.Attributes[_configLatitude] = null;
                                entity.Attributes[_configGeocodeStatus] = "No address to generate a Latitude and Longitude";
                                entity.Attributes[_configGeocodeDate] = null;
                            }
                        }
                    }//override?
                    else
                    {
                        entity.Attributes[_configGeocodeStatus] = "Geocode overridden";
                        entity.Attributes[_configGeocodeDate] = null;
                    }
                }
            }
            catch (Exception ex)
            {
                tracer.Trace("Writing outer error message from Exception");

                throw new InvalidPluginExecutionException(ex.Message);
            }
        }

        /// <summary>
        /// GetEnvironmentVariable
        ///     uses fetch xml to get the the values for the needed environment variable in d365
        /// </summary>
        /// <param name="service"></param>
        /// <param name="envVariableName"></param>
        /// <returns></returns>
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

        /// <summary>
        /// getLatLong
        ///     function to make web api call to bing to get latitude and longitude from address
        /// </summary>
        /// <param name="uri"></param>
        /// <param name="address"></param>
        /// <param name="mapKey"></param>
        /// <returns></returns>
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
            catch (Exception ex)
            {
                return "ERROR: " + ex.Message;
            }
        }

        /// <summary>
        /// Deserialize
        ///     function to take bing map data and place in pre-defined class
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="json"></param>
        /// <returns></returns>

        public T Deserialise<T>(string json)
        {
            DataContractJsonSerializer deserializer = new DataContractJsonSerializer(typeof(T));
            using (MemoryStream stream = new MemoryStream(Encoding.Unicode.GetBytes(json)))
            {
                T result = (T)deserializer.ReadObject(stream);
                return result;
            }
        }

        /// <summary>
        /// This function is used to retrieve the optionset value using the optionset text label
        /// </summary>
        /// <param name="service"></param>
        /// <param name="entityName"></param>
        /// <param name="attributeName"></param>
        /// <param name="selectedLabel"></param>
        /// <returns></returns>
        private int GetOptionsSetValueForLabel(IOrganizationService service, string entityName, string attributeName, string selectedLabel)
        {

            RetrieveAttributeRequest retrieveAttributeRequest = new
            RetrieveAttributeRequest
            {
                EntityLogicalName = entityName,
                LogicalName = attributeName,
                RetrieveAsIfPublished = true
            };
            // Execute the request.
            RetrieveAttributeResponse retrieveAttributeResponse = (RetrieveAttributeResponse)service.Execute(retrieveAttributeRequest);
            // Access the retrieved attribute.
            Microsoft.Xrm.Sdk.Metadata.PicklistAttributeMetadata retrievedPicklistAttributeMetadata = (Microsoft.Xrm.Sdk.Metadata.PicklistAttributeMetadata)
            retrieveAttributeResponse.AttributeMetadata;// Get the current options list for the retrieved attribute.
            OptionMetadata[] optionList = retrievedPicklistAttributeMetadata.OptionSet.Options.ToArray();
            int selectedOptionValue = 0;
            foreach (OptionMetadata oMD in optionList)
            {
                if (oMD.Label.LocalizedLabels[0].Label.ToString().ToLower() == selectedLabel.ToLower())
                {
                    selectedOptionValue = oMD.Value.Value;
                    break;
                }
            }
            return selectedOptionValue;
        }
        /// <summary>
        /// This function is used to retrieve the optionset labek using the optionset value
        /// </summary>
        /// <param name="service"></param>
        /// <param name="entityName"></param>
        /// <param name="attributeName"></param>
        /// <param name="selectedValue"></param>
        /// <returns></returns>
        private string GetOptionsSetTextForValue(IOrganizationService service, string entityName, string attributeName, int selectedValue)
        {

            RetrieveAttributeRequest retrieveAttributeRequest = new
            RetrieveAttributeRequest
            {
                EntityLogicalName = entityName,
                LogicalName = attributeName,
                RetrieveAsIfPublished = true
            };
            // Execute the request.
            RetrieveAttributeResponse retrieveAttributeResponse = (RetrieveAttributeResponse)service.Execute(retrieveAttributeRequest);
            // Access the retrieved attribute.
            Microsoft.Xrm.Sdk.Metadata.PicklistAttributeMetadata retrievedPicklistAttributeMetadata = (Microsoft.Xrm.Sdk.Metadata.PicklistAttributeMetadata)
            retrieveAttributeResponse.AttributeMetadata;// Get the current options list for the retrieved attribute.
            OptionMetadata[] optionList = retrievedPicklistAttributeMetadata.OptionSet.Options.ToArray();
            string selectedOptionLabel = null;
            foreach (OptionMetadata oMD in optionList)
            {
                if (oMD.Value == selectedValue)
                {
                    selectedOptionLabel = oMD.Label.LocalizedLabels[0].Label.ToString();
                    break;
                }
            }
            return selectedOptionLabel;
        }

        /// <summary>
        /// determines if a string representing a country is us or canada
        /// </summary>
        /// <param name="country"></param>
        /// <returns></returns>
        private bool isThisCountryNorthAmerica(string country)
        {
            var countries = new List<string> { "us", "usa", "us of a", "united states", "united states of america", "canada", "ca", "can" };

            bool contains = countries.Contains(country.ToLower(), StringComparer.OrdinalIgnoreCase);

            if (contains)
            {
                return true;
            }

            return false;
        }


        /// <summary>
        /// PluginStages enumeration 
        /// </summary>
        public enum PluginStages
        {
            PreValidation = 10,
            PreOperation = 20,
            MainOperation = 30,
            PostOperation = 40
        }

        /// <summary>
        /// PluginConfiguration
        ///     Assists in reading configuration xml defined in the sdk message associated with this plugin
        /// </summary>
        class PluginConfiguration
        {
            /// <summary>
            /// isFieldRequired
            ///     reads a noed from the xml configuration to determine if the field it represents is required
            /// </summary>
            /// <param name="doc"></param>
            /// <param name="key"></param>
            /// <returns></returns>
            public static bool isFieldRequired(XmlDocument doc, string key)
            {
                XmlNode node = doc.SelectSingleNode(String.Format("Settings/setting[@name='{0}']", key));

                if (node != null)
                {
                    XmlAttribute a = node.Attributes["required"];
                    if (a != null)
                        return Convert.ToBoolean(a.Value);
                    else
                        return false;
                }
                else
                    return false;
            }

            /// <summary>
            /// GetValueNode
            /// </summary>
            /// <param name="doc"></param>
            /// <param name="key"></param>
            /// <returns></returns>
            private static string GetValueNode(XmlDocument doc, string key)
            {
                XmlNode node = doc.SelectSingleNode(String.Format("Settings/setting[@name='{0}']", key));

                if (node != null)
                {
                    return node.SelectSingleNode("value").InnerText;
                }
                return string.Empty;
            }

            /// <summary>
            /// GetConfigDataGuid
            /// </summary>
            /// <param name="doc"></param>
            /// <param name="label"></param>
            /// <returns></returns>
            public static Guid GetConfigDataGuid(XmlDocument doc, string label)
            {
                string tempString = GetValueNode(doc, label);

                if (tempString != string.Empty)
                {
                    return new Guid(tempString);
                }
                return Guid.Empty;
            }

            /// <summary>
            /// GetConfigDataBool
            /// </summary>
            /// <param name="doc"></param>
            /// <param name="label"></param>
            /// <returns></returns>
            public static bool GetConfigDataBool(XmlDocument doc, string label)
            {
                bool retVar;

                if (bool.TryParse(GetValueNode(doc, label), out retVar))
                {
                    return retVar;
                }
                else
                {
                    return false;
                }
            }

            /// <summary>
            /// GetConfigDataInt
            /// </summary>
            /// <param name="doc"></param>
            /// <param name="label"></param>
            /// <returns></returns>
            public static int GetConfigDataInt(XmlDocument doc, string label)
            {
                int retVar;

                if (int.TryParse(GetValueNode(doc, label), out retVar))
                {
                    return retVar;
                }
                else
                {
                    return -1;
                }
            }

            /// <summary>
            /// GetConfigDataString 
            /// </summary>
            /// <param name="doc"></param>
            /// <param name="label"></param>
            /// <returns></returns>
            public static string GetConfigDataString(XmlDocument doc, string label)
            {
                return GetValueNode(doc, label);
            }
        }
    }
}
