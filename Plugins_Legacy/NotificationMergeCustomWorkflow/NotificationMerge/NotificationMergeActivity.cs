using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.Xrm.Sdk.Workflow;
using System;
using System.Activities;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NotificationMerge
{
    public class NotificationMergeActivity : CodeActivity
    {
        [Input("Notification Content ID")]
        public InArgument<string> NotificationId { get; set; }

        [Input("Payload")]
        public InArgument<string> Payload { get; set; }

        [Output("Merged HTML")]
        public OutArgument<string> MergedHtml { get; set; }

        [Output("Merged Subject")]
        public OutArgument<string> MergedSubject { get; set; }

        protected override void Execute(CodeActivityContext executionContext)
        {
            ITracingService tracer = executionContext.GetExtension<ITracingService>();
            IWorkflowContext context = executionContext.GetExtension<IWorkflowContext>();
            IOrganizationServiceFactory serviceFactory = executionContext.GetExtension<IOrganizationServiceFactory>();
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                string result = "HTML could not be merged, please consult with your system administrator.";
                string subject = "";
                string notificationId = "";
                string payload = "";
                notificationId = this.NotificationId.Get(executionContext);
                payload = this.Payload.Get(executionContext);
                tracer.Trace($"Payload raw: {payload}");
                payload = SanitizeJson(payload); // Fix characters that need encoding like page breaks, double-quotes, etc.
                tracer.Trace($"Payload sanitized: {payload}");
                if (!string.IsNullOrEmpty(notificationId) && !string.IsNullOrEmpty(payload))
                {
                    FilterExpression filterNotification = new FilterExpression();
                    filterNotification.AddCondition("avtex_notificationcontentid", ConditionOperator.Equal, new Guid(notificationId));
                    filterNotification.AddCondition("statecode", ConditionOperator.Equal, 0); // active
                    var notificationRecord = FetchMultipleRecords("avtex_notificationcontent", filterNotification, new ColumnSet(new string[] { "avtex_emailcontent", "avtex_bardalogoid", "avtex_subjectline" }), service).FirstOrDefault();
                    if (notificationRecord != null)
                    {
                        tracer.Trace("Notification found");
                        string htmlTemplate = notificationRecord.GetAttributeValue<string>("avtex_emailcontent");
                        string subjectLine = notificationRecord.GetAttributeValue<string>("avtex_subjectline");
                        if (htmlTemplate != null)
                        {
                            // Serialize into dictionary since no fixed schema is in use
                            Dictionary<string, string> payloadDictionary = JsonSerializer.Deserialize<Dictionary<string, string>>(payload);
                            tracer.Trace("Passed serialization");
                            // Add logo - Based on placeholder [[Image Source]]
                            if (htmlTemplate.IndexOf("[[Image Source]]") != -1)
                            {
                                if (notificationRecord["avtex_bardalogoid"] != null)
                                {
                                    var logoRecord = service.Retrieve("avtex_bardalogo", notificationRecord.GetAttributeValue<EntityReference>("avtex_bardalogoid").Id, new ColumnSet(new string[] { "avtex_bardalogobase64" }));
                                    if (logoRecord != null)
                                    {
                                        payloadDictionary.Add("[[Image Source]]", logoRecord.GetAttributeValue<string>("avtex_bardalogobase64"));
                                    }
                                }
                                else
                                {
                                    payloadDictionary.Add("[[Image Source]]", "<strong>ERROR: Logo not present in notification record</strong>");
                                }
                            }
                            tracer.Trace($"Placeholders found: {payloadDictionary.Count}");
                            // Loop thru each dynamic object: html body
                            foreach (var singleObject in payloadDictionary)
                            {
                                string pattern = $@"{Regex.Escape(singleObject.Key)}";
                                tracer.Trace($"Pattern: {pattern}");
                                //tracer.Trace($"Before: {singleObject.Value}");
                                string value = UnescapeJsonValue(singleObject.Value ?? string.Empty);
                                //tracer.Trace($"After: {value}");
                                htmlTemplate = Regex.Replace(htmlTemplate, pattern, value);
                            }
                            // Loop thru each dynamic object: subject line
                            foreach (var singleObject in payloadDictionary)
                            {
                                string pattern = $@"{Regex.Escape(singleObject.Key)}";
                                string value = UnescapeJsonValue(singleObject.Value ?? string.Empty); // Issue } if last element is part of the Subject
                                subjectLine = Regex.Replace(subjectLine, pattern, value);
                            }
                            subject = subjectLine;
                            subject = subject.Replace("\"\n}", "");
                            // Fetch stylesheet for notifications
                            string notificationStylesheet = ReadWebresource("avtex_notificationcontentstyle.css", service, tracer);
                            notificationStylesheet = notificationStylesheet.Replace("\r", "").Replace("\n", "");
                            // Compose html and head tags for specific styling
                            string htmlTags = "<!DOCTYPE html><html lang='en'><head><meta charset='UTF-8'><meta name='viewport' content='width=device-width, initial-scale=1.0'><style>"+
                                    notificationStylesheet + "</style></head><body>";
                            //
                            result = $"{htmlTags}{htmlTemplate}</body></html>"; 
                            result = result.Replace("\"\n}", "");
                            
                        }
                    }
                }
                //              
                this.MergedHtml.Set(executionContext, result);
                this.MergedSubject.Set(executionContext, subject);
            }
            catch (Exception e)
            {
                throw new InvalidPluginExecutionException(e.Message);
            }
        }
        #region helpers

        public string SanitizeJson(string rawJson)
        {
            var lines = rawJson.Split(new[] { '\n' }, StringSplitOptions.None);
            var output = new StringBuilder();
            output.Append("{");

            int i = 0;
            while (i < lines.Length)
            {
                string line = lines[i].Trim();

                int colonIndex = line.IndexOf(':');
                if (colonIndex > 0 && line.StartsWith("\"[[") && line.Contains("]]\""))
                {
                    string key = line.Substring(0, colonIndex).Trim().TrimEnd(',');
                    string valuePart = line.Substring(colonIndex + 1).Trim().TrimEnd(',', '\r');

                    // Remove starting quote if present
                    if (valuePart.StartsWith("\""))
                        valuePart = valuePart.Substring(1);

                    var valueBuilder = new StringBuilder();
                    valueBuilder.Append(valuePart);

                    // Accumulate multi-line value
                    while ((i + 1) < lines.Length && !lines[i + 1].TrimStart().StartsWith("\"[["))
                    {
                        i++;
                        string nextLine = lines[i].TrimEnd('\r');
                        valueBuilder.Append("\n").Append(nextLine);
                    }

                    string fullValue = valueBuilder.ToString();

                    // Remove final quote or orphaned `"}`
                    if (fullValue.EndsWith("\" }"))
                        fullValue = fullValue.Substring(0, fullValue.Length - 3);
                    else if (fullValue.EndsWith("\"}"))
                        fullValue = fullValue.Substring(0, fullValue.Length - 2);
                    else if (fullValue.EndsWith("\""))
                        fullValue = fullValue.Substring(0, fullValue.Length - 1);

                    string escapedValue = EscapeJsonValue(fullValue.Trim());

                    output.AppendFormat("{0}:\"{1}\",", key, escapedValue);
                }

                i++;
            }

            if (output.Length > 1 && output[output.Length - 1] == ',')
                output.Length--;

            output.Append("}");
            return output.ToString();
        }

        public string EscapeJsonValue(string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\b", "\\b")
                .Replace("\f", "\\f")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r")
                .Replace("\t", "\\t");
        }

        public string UnescapeJsonValue(string value)
        {
            return value
                .Replace("\\\"", "\"")
                .Replace("\\\\", "\\")
                .Replace("\\n", "\n")
                .Replace("\\r", "\r")
                .Replace("\\t", "\t")
                .Replace("\\b", "\b")
                .Replace("\\f", "\f");
        }


        public string ReadWebresource(string webResourceName, IOrganizationService service, ITracingService tracer)
        {
            string result = string.Empty;
            var filter = new FilterExpression();
            filter.AddCondition("name", ConditionOperator.Equal, webResourceName);
            var columns = new ColumnSet("content");
            var entity = this.FetchMultipleRecords("webresource", filter, columns, service).FirstOrDefault();
            if (entity == null || !entity.Contains("content"))
            {
                tracer.Trace($"{webResourceName} was not found or does not contain 'content'.");
                return result;
            }
            try
            {
                // Decode the Base64 content.
                string encodedContent = entity.GetAttributeValue<string>("content");
                result = Encoding.UTF8.GetString(Convert.FromBase64String(encodedContent));
            }
            catch (Exception ex)
            {
                tracer.Trace($"Error decoding content from {webResourceName}: {ex.Message}");
            }
            return result;
        }

        public List<Entity> FetchMultipleRecords(string entityName, FilterExpression filter, ColumnSet columnset, IOrganizationService crmService)
        {
            List<Entity> fetchedRecords = new List<Entity>();
            if (!string.IsNullOrEmpty(entityName))
            {
                RetrieveMultipleRequest retrieveRequest = new RetrieveMultipleRequest();
                QueryExpression query = new QueryExpression();
                query.EntityName = entityName;
                query.ColumnSet = columnset;
                query.Criteria = filter;
                query.NoLock = true;
                retrieveRequest.Query = query;
                RetrieveMultipleResponse retrieveResponse = (RetrieveMultipleResponse)crmService.Execute(retrieveRequest);
                fetchedRecords = retrieveResponse.EntityCollection.Entities.ToList();
            }
            //
            return fetchedRecords;
        }

        #endregion
    }
}