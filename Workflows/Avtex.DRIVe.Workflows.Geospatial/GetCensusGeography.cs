// Reverse engineered
// 10/25/2023

using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Activities;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using System.ServiceModel;
using System.Text;

 

namespace Geospatial
{
    public class GetCensusGeography : CodeActivity
    {
        private string api = "https://geocoding.geo.census.gov/geocoder/geographies/";

 

        private string query = "x=-122.324512&y=37.565818&benchmark=4&vintage=4&layers=all&format=json";

 

        private string searchType = "coordinates?";

 

        [Output("Geography Reference")]
        [ReferenceTarget("avtex_geography")]
        public OutArgument<EntityReference> GeographyRef
        {
            get;
            set;
        }

 

        [Output("Message Output")]
        public OutArgument<string> MsgOutput
        {
            get;
            set;
        }

 

        private bool returnOrThrow
        {
            get;
            set;
        }

 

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

 

        public GetCensusGeography()
        {
        }

 

        private Guid CreateCensusGeography(EntityReference locationRef, string layers, IOrganizationService service, ITracingService trace)
        {
            Guid guid;
            try
            {
                WebClient webClient = new WebClient();
                byte[] numArray = webClient.DownloadData(string.Concat(this.api, this.searchType, this.query));
                string str = Encoding.UTF8.GetString(numArray);
                dynamic obj = JsonConvert.DeserializeObject<JObject>(str);
                if (obj == (dynamic)null)
                {
                    guid = new Guid("00000000-0000-0000-0000-000000000000");
                }
                else
                {
                    JObject jObject = (JObject)obj.result.input.benchmark;
                    JObject jObject1 = (JObject)obj.result.input.vintage;
                    Entity entity = new Entity("avtex_geography");
                    entity["avtex_benchmarkcode"] = jObject.get_Item("id");
                    entity["avtex_benchmark"] = jObject.get_Item("benchmarkName");
                    entity["avtex_vintagecode"] = jObject1.get_Item("id");
                    entity["avtex_vintage"] = jObject1.get_Item("vintageName");
                    Guid guid1 = service.Create(entity);
                    EntityReferenceCollection entityReferenceCollection = new EntityReferenceCollection();
                    foreach (JObject jObject2 in (JArray)obj.result.geographies["States"])
                    {
                        Entity name = new Entity("avtex_variable");
                        name["avtex_name"] = jObject2.Children<JProperty>().FirstOrDefault<JProperty>().get_Name();
                        name["avtex_value"] = jObject2.Children<JProperty>().FirstOrDefault<JProperty>().get_Value();
                        entityReferenceCollection.Add(new EntityReference("avtex_variable", service.Create(name)));
                    }
                    if (entityReferenceCollection.Count > 0)
                    {
                        Relationship relationship = new Relationship("avtex_variable_mto1_geography");
                        service.Associate(locationRef.LogicalName, locationRef.Id, relationship, entityReferenceCollection);
                    }
                    guid = guid1;
                }
            }
            catch (WebException webException1)
            {
                WebException webException = webException1;
                string empty = string.Empty;
                if (webException.Response != null)
                {
                    using (StreamReader streamReader = new StreamReader(webException.Response.GetResponseStream()))
                    {
                        empty = streamReader.ReadToEnd();
                    }
                    webException.Response.Close();
                }
                throw new InvalidPluginExecutionException(empty);
            }
            catch (Exception exception)
            {
                throw new InvalidPluginExecutionException(exception.Message);
            }
            return guid;
        }

 

        protected override void Execute(CodeActivityContext context)
        {
            IWorkflowContext extension = context.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory organizationServiceFactory = context.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService organizationService = organizationServiceFactory.CreateOrganizationService(new Guid?(extension.InitiatingUserId)) ?? organizationServiceFactory.CreateOrganizationService(null);
            ITracingService tracingService = context.GetExtension<ITracingService>();
            this.returnOrThrow = false;
            ColumnSet columnSet = new ColumnSet(true);
            try
            {
                Guid primaryEntityId = extension.PrimaryEntityId;
                string primaryEntityName = extension.PrimaryEntityName;
                tracingService.Trace(primaryEntityName, Array.Empty<object>());
                organizationService.Retrieve(primaryEntityName, primaryEntityId, columnSet);
                Guid guid = this.CreateCensusGeography(new EntityReference(primaryEntityName, primaryEntityId), "all", organizationService, tracingService);
                if (guid != Guid.Empty)
                {
                    this.MsgOutput.Set(context, "Success");
                    this.GeographyRef.Set(context, new EntityReference("avtex_geography", guid));
                }
            }
            catch (FaultException<OrganizationServiceFault> faultException1)
            {
                FaultException<OrganizationServiceFault> faultException = faultException1;
                tracingService.Trace(faultException.Message, Array.Empty<object>());
                throw new InvalidPluginExecutionException(faultException.Detail.Message);
            }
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