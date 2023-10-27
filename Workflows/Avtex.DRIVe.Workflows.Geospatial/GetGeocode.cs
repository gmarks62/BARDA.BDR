// Reverse engineered
// 10/25/2023

[6:40 PM] v-Antonio Lozada

using Microsoft.Xrm.Sdk;

using Microsoft.Xrm.Sdk.Query;

using Microsoft.Xrm.Sdk.Workflow;

using System;

using System.Activities;

using System.Runtime.CompilerServices;

using System.ServiceModel;

 

namespace Geospatial

{

    public class GetGeocode : CodeActivity

    {

        [Input("Many To Many Relationship Name")]

        public InArgument<string> MtoM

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

 

        [Input("Tag Picker Field Name")]

        public InArgument<string> TagPicker

        {

            get;

            set;

        }

 

        public GetGeocode()

        {

        }

 

        protected override void Execute(CodeActivityContext context)

        {

            IWorkflowContext extension = context.GetExtension<IWorkflowContext>();

            IOrganizationServiceFactory organizationServiceFactory = context.GetExtension<IOrganizationServiceFactory>();

            IOrganizationService organizationService = organizationServiceFactory.CreateOrganizationService(new Guid?(extension.InitiatingUserId)) ?? organizationServiceFactory.CreateOrganizationService(null);

            ITracingService tracingService = context.GetExtension<ITracingService>();

            tracingService.Trace("AssemblyVersion 1.6.*", Array.Empty<object>());

            this.returnOrThrow = false;

            string str = "";

            ColumnSet columnSet = new ColumnSet();

            try

            {

                Guid primaryEntityId = extension.PrimaryEntityId;

                string primaryEntityName = extension.PrimaryEntityName;

                tracingService.Trace(primaryEntityName, Array.Empty<object>());

                organizationService.Retrieve(primaryEntityName, primaryEntityId, columnSet);

                throw new InvalidPluginExecutionException(str);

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