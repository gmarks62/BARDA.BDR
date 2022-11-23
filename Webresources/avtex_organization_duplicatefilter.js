//sc_names
//sc_aliases
//sc_emaildomains

var ctx = {};//debugging
//triggered onload and onsave
function FilterSubGrids(context)
{
	console.log("FilterSubGrids 2");
	console.log(context);

	var formContext = context.getFormContext();
	ctx.c = context;
	ctx.fc = formContext;

	FilterNames(context);
	FilterAliases(context);
	FilterEmailDomains(context);
}

function FilterNames(context)
{
	var formContext = context.getFormContext();
	var nameAttribute = formContext.getAttribute("name");
	if(nameAttribute)
	{
		console.log("got nameAttribute");
		var nameValue = nameAttribute.getValue();
		if(!nameValue) {
			return;
		}
		
		console.log("got nameValue: " + nameValue);
		var subGridName = formContext.getControl("sc_names");
		subGridName.setFilterXml("<filter type='and'><condition attribute='statecode' operator='eq' value='0' /><condition attribute='name' operator='like' value='%"+nameValue+"%' /></filter>");//case insensitive match
		console.log("FXML:" + subGridName.getFilterXml());
		subGridName.refresh();
	}
}

function FilterAliases(context)
{
	var formContext = context.getFormContext();
	var aliasRollupAttribute = formContext.getAttribute("avtex_aliasrollup");

	var nameValue = "";
	var nameAttribute = formContext.getAttribute("name");
	if(nameAttribute)
	{
		nameValue = nameAttribute.getValue();
		console.log("got nameValue " + nameValue);
	}

	if(aliasRollupAttribute)
	{
		var aliasRollupValue = aliasRollupAttribute.getValue();

		if(!aliasRollupValue) {
			aliasRollupValue = nameValue; //if there are no aliases, treat the name as the alias
		}
		console.log("got aliasRollupValue: " + aliasRollupValue);

		var aliases = aliasRollupValue.split('\n');

		console.log("aliases");
		console.log(aliases);

		if(!aliases)
		{
			return;
		}

		var subGridAliases = formContext.getControl("sc_aliases");

		var filterString = "<filter type='and'>\n";
		   filterString += "  <filter type='and'>\n";
		   filterString += "    <condition attribute='statecode' operator='eq' value='0' />\n";
		   filterString += "  </filter>";
		   filterString += "  <filter type='or'>\n";

		for(var i=0; i<aliases.length; i++)
		{
			var nextAlias = aliases[i];
			if(nextAlias.length < 1) {
				continue;
			}
			console.log(nextAlias);
			filterString += "    <condition attribute='avtex_aliasrollup' operator='like' value='%"+nextAlias+"%' />\n";

		}

		//check the name of the active org as a possible alias on any other org
		if(nameValue.length > 0) {
			filterString += "    <condition attribute='avtex_aliasrollup' operator='like' value='%"+nameValue+"%' />\n";
		}

		filterString += "  </filter>";
		filterString += "</filter>";

		subGridAliases.setFilterXml(filterString);
		console.log("FXML:" + subGridAliases.getFilterXml());
		subGridAliases.refresh();
	}
}

function FilterEmailDomains(context)
{
	console.log("FilterEmailDomains");
	var formContext = context.getFormContext();

	var nameValue = "";
	var nameAttribute = formContext.getAttribute("name");
	if(nameAttribute)
	{
		nameValue = nameAttribute.getValue();
		console.log("got nameValue " + nameValue);
	}

	var emailRollupAttribute = formContext.getAttribute("avtex_emailaddressrollup");

	if(emailRollupAttribute)
	{
		var emailRollupValue = emailRollupAttribute.getValue();
		console.log("got emailRollupValue: " + emailRollupValue);

		if(!emailRollupValue)
		{
			emailRollupValue = nameValue;
		}

		var emails = emailRollupValue.split('\n');

		console.log("emails");
		console.log(emails);

		if(!emails)
		{
			return;
		}

		var subGridEmails = formContext.getControl("sc_emaildomains");

		var filterString = "<filter type='and'>\n";
		   filterString += "  <filter type='and'>\n";
		   filterString += "    <condition attribute='statecode' operator='eq' value='0' />\n";
		   filterString += "  </filter>";
		   filterString += "  <filter type='or'>\n";
		for(var i=0; i<emails.length; i++)
		{
			var nextEmail = emails[i];
			if(nextEmail.length < 1) {
				continue;
			}
			console.log(nextEmail);
			filterString += "<condition attribute='avtex_emailaddressrollup' operator='like' value='%"+nextEmail+"%' />\n";

		}

		filterString += "  </filter>";
		filterString += "</filter>";

		subGridEmails.setFilterXml(filterString);
		console.log("FXML:" + subGridEmails.getFilterXml());
		subGridEmails.refresh();
	}
}