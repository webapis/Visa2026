using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using DevExpress.Data.Filtering;
using DevExpress.ExpressApp;
using DevExpress.Persistent.BaseImpl.EF;
using System.Linq;
using System.Text.RegularExpressions;
using DevExpress.Data.Filtering.Helpers;

namespace Visa2026.Module.BusinessObjects
{
    public static class CrossObjectSyncHelper
    {
        private static ConcurrentDictionary<string, List<SyncRuleDefinition>> _ruleCache = new();

        public static void InvalidateCache()
        {
            _ruleCache.Clear();
        }

        public static void SyncOnSave(BaseObject sourceObject)
        {
            if (sourceObject == null || sourceObject.GCRecord != 0) return;
            var objectSpace = ObjectSpaceHelper.Get(sourceObject);
            if (objectSpace == null) return;

            // Execute rules that must run on EVERY save (new or update)
            ExecuteDbRules(sourceObject, SyncTriggerType.Save);

            if (objectSpace.IsNewObject(sourceObject))
            {
                // Execute Create-specific rules
                ExecuteDbRules(sourceObject, SyncTriggerType.Create);
            }
            else
            {
                // Execute Update-specific rules
                ExecuteDbRules(sourceObject, SyncTriggerType.Update);
            }
        }

        public static void SyncOnCreate(BaseObject sourceObject)
        {
            if (sourceObject == null) return;

            // Execute Dynamic DB Rules
            ExecuteDbRules(sourceObject, SyncTriggerType.Create);
        }

        public static void SyncOnDelete(BaseObject sourceObject)
        {
            if (sourceObject == null) return;

            // Execute Dynamic DB Rules
            ExecuteDbRules(sourceObject, SyncTriggerType.Delete);
        }

        public static void SyncOnPropertyChanged(BaseObject sourceObject, string propertyName, object oldValue = null)
        {
            if (sourceObject == null) return;

            // Execute Dynamic DB Rules for Property Changed
            ExecuteDbRules(sourceObject, SyncTriggerType.PropertyChanged, propertyName, oldValue);
        }

        private static void ExecuteDbRules(BaseObject sourceObject, SyncTriggerType trigger, string changedPropertyName = null, object oldValue = null)
        {
            // We need an ObjectSpace to query the rules.
            var objectSpace = ObjectSpaceHelper.Get(sourceObject);
            if (objectSpace == null) return;

            var realType = objectSpace.GetObjectType(sourceObject);
            var typeName = realType.FullName;

            System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper] Executing DB rules for {realType.Name} (ID: {((BaseObject)sourceObject).ID}) on trigger: {trigger}");
            
            // 1. Fetch active rules for this type and trigger
            if (!_ruleCache.TryGetValue(typeName, out var typeRules))
            {
                var loadedRules = objectSpace.GetObjectsQuery<SyncRule>()
                    .Where(r => r.IsActive && r.SourceTypeFullName == typeName)
                    .Select(r => new SyncRuleDefinition
                    {
                        ID = r.ID,
                        Name = r.Name,
                        TriggerType = r.TriggerType,
                        SourceProperty = r.SourceProperty,
                        SourceValue = r.SourceValue,
                        SourceCriteria = r.SourceCriteria,
                        TargetPath = r.TargetPath,
                        TargetMatchCriteria = r.TargetMatchCriteria,
                        TargetProperty = r.TargetProperty,
                        TargetValue = r.TargetValue
                    })
                    .ToList();
                typeRules = loadedRules;
                _ruleCache.TryAdd(typeName, typeRules);
            }

            var rules = typeRules.Where(r => r.TriggerType == trigger);
            if (trigger == SyncTriggerType.PropertyChanged && !string.IsNullOrEmpty(changedPropertyName))
            {
                rules = rules.Where(r => r.SourceProperty == changedPropertyName);
            }

            var rulesList = rules.ToList();

            if (rulesList.Count == 0) return;

            System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper] Found {rulesList.Count} matching DB rule(s).");

            foreach (var rule in rulesList)
            {
                System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper]  -> Evaluating rule: '{rule.Name}' (ID: {rule.ID})");
                try
                {
                    // 1.5 Check Source Property Value (if defined)
                    if (!string.IsNullOrEmpty(rule.SourceProperty) && !string.IsNullOrEmpty(rule.SourceValue))
                    {
                        var sourceProp = realType.GetProperty(rule.SourceProperty);
                        if (sourceProp != null)
                        {
                            var currentValue = sourceProp.GetValue(sourceObject)?.ToString();
                            // FIX: Use Case-Insensitive comparison to handle "True" vs "true"
                            if (!string.Equals(currentValue, rule.SourceValue, StringComparison.OrdinalIgnoreCase))
                            {
                                System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper]     - SKIPPED: Source property '{rule.SourceProperty}' value '{currentValue}' does not match required value '{rule.SourceValue}'.");
                                CreateLog(objectSpace, rule, sourceObject, SyncRuleLogStatus.Info, $"Rule skipped because source property '{rule.SourceProperty}' value '{currentValue}' did not match required value '{rule.SourceValue}'.");
                                continue;
                            }
                        }
                    }

                    // 2. Check Source Criteria (if defined)
                    if (!string.IsNullOrEmpty(rule.SourceCriteria))
                    {
                        var evaluator = new ExpressionEvaluator(TypeDescriptor.GetProperties(sourceObject), CriteriaOperator.Parse(rule.SourceCriteria), false, new ICustomFunctionOperator[] { new LikeCustomFunction() });
                        if (!(bool)evaluator.Evaluate(sourceObject)) {
                            System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper]     - SKIPPED: Source object does not match criteria '{rule.SourceCriteria}'.");
                            CreateLog(objectSpace, rule, sourceObject, SyncRuleLogStatus.Info, $"Rule skipped because the source object did not match the criteria: {rule.SourceCriteria}");
                            continue;
                        }
                    }

                    // 3. Navigate to Target (Handle nested paths like "WorkPermit.ApplicationProfileInstance.ApplicationItems")
                    object currentContext = sourceObject;
                    
                    if (string.Equals(rule.TargetPath, "@Self", StringComparison.OrdinalIgnoreCase))
                    {
                        // Target is the source object itself
                    }
                    else if (string.Equals(rule.TargetPath, "@OldValue", StringComparison.OrdinalIgnoreCase))
                    {
                        currentContext = oldValue;
                    }
                    else
                    {
                        foreach (var part in rule.TargetPath.Split('.'))
                        {
                            if (currentContext == null) break;
                            var prop = currentContext.GetType().GetProperty(part);
                            if (prop == null) { currentContext = null; break; }
                            currentContext = prop.GetValue(currentContext);
                        }
                    }

                    if (currentContext == null) {
                        System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper]     - SKIPPED: Target path '{rule.TargetPath}' resulted in a null object.");
                        CreateLog(objectSpace, rule, sourceObject, SyncRuleLogStatus.Warning, $"Target path '{rule.TargetPath}' resulted in a null object.");
                        continue;
                    }

                    // 4. Handle Collections vs Single Objects
                    IEnumerable<object> targets;
                    if (currentContext is System.Collections.IEnumerable list && !(currentContext is string))
                    {
                        targets = list.Cast<object>();
                    }
                    else
                    {
                        targets = new[] { currentContext };
                    }

                    // 5. Filter Targets based on Match Criteria
                    if (!string.IsNullOrEmpty(rule.TargetMatchCriteria))
                    {
                        // Use Regex to replace @Source parameters with values
                        var parameters = new List<object>();
                        string processedString = rule.TargetMatchCriteria;
                        
                        try 
                        {
                            processedString = Regex.Replace(rule.TargetMatchCriteria, @"['""]?@Source\.([\w\.]+)['""]?", match =>
                            {
                                var path = match.Groups[1].Value;
                                var sourceEvaluator = new ExpressionEvaluator(new EvaluatorContextDescriptorDefault(realType), CriteriaOperator.Parse(path));
                                var value = sourceEvaluator.Evaluate(sourceObject);
                                parameters.Add(value);
                                return "?";
                            });
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper]     - ERROR parsing criteria '{rule.TargetMatchCriteria}': {ex.Message}");
                            CreateLog(objectSpace, rule, sourceObject, SyncRuleLogStatus.Error, $"Error parsing criteria: {ex.Message}");
                            continue;
                        }

                        var processedCriteria = CriteriaOperator.Parse(processedString, parameters.ToArray());
                        System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper]     - Processed Criteria: {processedCriteria}");
                        
                        // Evaluate the processed criteria against the target objects
                        var targetType = targets.FirstOrDefault()?.GetType();
                        if (targetType != null && !ReferenceEquals(processedCriteria, null))
                        {
                            var evaluatorContextDescriptor = new EvaluatorContextDescriptorDefault(targetType);
                            var evaluator = new ExpressionEvaluator(evaluatorContextDescriptor, processedCriteria, false, new ICustomFunctionOperator[] { new LikeCustomFunction() });
                            targets = targets.Where(t => (bool)(evaluator.Evaluate(t) ?? false)).ToList();
                        }

                        if (!targets.Any())
                        {
                            System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper]     - No targets matched criteria '{rule.TargetMatchCriteria}'.");
                            CreateLog(objectSpace, rule, sourceObject, SyncRuleLogStatus.Info, $"No targets matched the criteria '{rule.TargetMatchCriteria}'.");
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper]     - Found {targets.Count()} target(s) after applying match criteria '{rule.TargetMatchCriteria}'.");
                        }
                    }

                    // 6. Apply Updates
                    int updatedCount = 0;
                    foreach (var target in targets)
                    {
                        object propOwner = target;
                        PropertyInfo targetProp = null;
                        var propPath = rule.TargetProperty.Split('.');

                        for (int i = 0; i < propPath.Length; i++)
                        {
                            if (propOwner == null)
                            {
                                string failedPath = string.Join(".", propPath.Take(i));
                                System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper]       - WARNING: Path traversal failed. Property '{failedPath}' was null.");
                                CreateLog(objectSpace, rule, sourceObject, SyncRuleLogStatus.Warning, $"Path traversal failed because property '{failedPath}' is null.");
                                targetProp = null; // Mark as failed
                                break;
                            }

                            targetProp = propOwner.GetType().GetProperty(propPath[i]);
                            if (targetProp == null)
                            {
                                System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper]       - WARNING: Property '{propPath[i]}' not found on type {propOwner.GetType().Name}.");
                                CreateLog(objectSpace, rule, sourceObject, SyncRuleLogStatus.Warning, $"Property '{propPath[i]}' not found on type {propOwner.GetType().Name} while traversing path '{rule.TargetProperty}'.");
                                break;
                            }

                            if (i < propPath.Length - 1)
                            {
                                propOwner = targetProp.GetValue(propOwner);
                            }
                        }

                        if (targetProp != null && propOwner != null)
                        {
                            if (targetProp.CanWrite)
                            {
                                object value;
                                if (string.Equals(rule.TargetValue, "@Source", StringComparison.OrdinalIgnoreCase))
                                {
                                    value = sourceObject;
                                }
                                else if (string.Equals(rule.TargetValue, "@Null", StringComparison.OrdinalIgnoreCase))
                                {
                                    value = null;
                                }
                                else if (rule.TargetValue.StartsWith("@PersonCurrent:", StringComparison.OrdinalIgnoreCase))
                                {
                                    string propertyName = rule.TargetValue.Substring("@PersonCurrent:".Length);
                                    value = PersonCurrentItems.ResolveFromSource(sourceObject, propertyName);
                                }
                                else if (rule.TargetValue.StartsWith("@Source.", StringComparison.OrdinalIgnoreCase))
                                {
                                    // Dynamic value from Source Object (e.g. "@Source.Employee.CurrentPassport")
                                    string path = rule.TargetValue.Substring(8); // Remove "@Source."
                                    var evaluator = new ExpressionEvaluator(new EvaluatorContextDescriptorDefault(realType), CriteriaOperator.Parse(path));
                                    value = evaluator.Evaluate(sourceObject);

                                    // Handle case where criteria returns a collection but target is a single object
                                    if (value is System.Collections.IEnumerable collection && !(value is string))
                                    {
                                        bool targetIsCollection = typeof(System.Collections.IEnumerable).IsAssignableFrom(targetProp.PropertyType) && targetProp.PropertyType != typeof(string);
                                        if (!targetIsCollection)
                                        {
                                            var enumerator = collection.GetEnumerator();
                                            value = enumerator.MoveNext() ? enumerator.Current : null;
                                        }
                                    }
                                }
                                else
                                {
                                    value = TypeDescriptor.GetConverter(targetProp.PropertyType).ConvertFromInvariantString(rule.TargetValue);
                                }

                                var targetId = (target is BaseObject bo) ? bo.ID.ToString() : "N/A";
                                System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper]       - UPDATING: Target {target.GetType().Name} (ID: {targetId}), setting property '{rule.TargetProperty}' to '{value}'.");
                                targetProp.SetValue(propOwner, value);
                                objectSpace.SetModified(propOwner);
                                updatedCount++;
                            }
                            else
                            {
                                System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper]       - WARNING: Final target property '{rule.TargetProperty}' is not writeable.");
                                CreateLog(objectSpace, rule, sourceObject, SyncRuleLogStatus.Warning, $"Final target property '{rule.TargetProperty}' is not writeable.");
                            }
                        }
                    }

                    if (updatedCount > 0)
                    {
                        CreateLog(objectSpace, rule, sourceObject, SyncRuleLogStatus.Success, $"Successfully updated {updatedCount} target(s).");
                    }
                }
                catch (Exception ex)
                {
                    // Log error but don't crash the save operation
                    System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper]  - ERROR executing SyncRule '{rule.Name}' (ID: {rule.ID}): {ex.Message}");
                    CreateLog(objectSpace, rule, sourceObject, SyncRuleLogStatus.Error, $"Error executing rule: {ex.Message}", ex.ToString());
                }
            }
        }

        private static void CreateLog(IObjectSpace objectSpace, SyncRuleDefinition ruleDef, BaseObject sourceObject, SyncRuleLogStatus status, string message, string details = null)
        {
            SyncRuleLog log = null;
            try
            {
                log = objectSpace.CreateObject<SyncRuleLog>();
                // Link to the persistent SyncRule object
                var syncRule = objectSpace.GetObjectByKey<SyncRule>(ruleDef.ID);
                if (syncRule != null)
                {
                    log.SyncRule = syncRule;
                    syncRule.Logs.Add(log);
                }

                log.Date = DateTime.Now;
                log.SourceObjectId = sourceObject.ID.ToString();
                log.Status = status;
                log.Message = message;
                log.Details = details;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[CrossObjectSyncHelper] Failed to create log: {ex.Message}");
                try
                {
                    // Attempt to cleanup zombie object to prevent validation errors on commit
                    if (log != null)
                    {
                        objectSpace.Delete(log);
                    }
                    else
                    {
                        var zombies = objectSpace.GetObjectsToSave(true)
                            .OfType<SyncRuleLog>()
                            .Where(l => objectSpace.IsNewObject(l) && l.SyncRule == null)
                            .ToList();
                        foreach (var zombie in zombies) objectSpace.Delete(zombie);
                    }
                }
                catch { /* Ignore cleanup errors */ }
            }
        }
    }

    public class SyncRuleDefinition
    {
        public Guid ID { get; set; }
        public string Name { get; set; }
        public SyncTriggerType TriggerType { get; set; }
        public string SourceProperty { get; set; }
        public string SourceValue { get; set; }
        public string SourceCriteria { get; set; }
        public string TargetPath { get; set; }
        public string TargetMatchCriteria { get; set; }
        public string TargetProperty { get; set; }
        public string TargetValue { get; set; }
    }
}