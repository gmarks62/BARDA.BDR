var ctx = {};//debugging
//triggered onload and onsave
function FilterSubGrids(context)
{
	console.log("FilterSubGrids 2");
	console.log(context);

	var formContext = context.getFormContext();
	ctx.c = context;
	ctx.fc = formContext;
	console.log("got formContext");

	FilterLastName(context);
	FilterPrimaryEmail(context);
	FilterPrimaryPhone(context);
}

function FilterLastName(context)
{
	var formContext = context.getFormContext();
	var lastNameAttribute = formContext.getAttribute("lastname");
	if(lastNameAttribute)
	{
		console.log("got lastNameAttribute");
		var lastNameValue = lastNameAttribute.getValue();

		if(!lastNameValue)
		{
			return;
		}
		console.log("got lastNameValue: " + lastNameValue);
		var subGridLastName = formContext.getControl("sc_lastname");
		subGridLastName.setFilterXml("<filter type='and'><condition attribute='statecode' operator='eq' value='0' /><condition attribute='lastname' operator='eq' value='"+lastNameValue+"' /></filter>");//case insensitive match
		console.log("FXML:" + subGridLastName.getFilterXml());
		subGridLastName.refresh();
	}
}

function FilterPrimaryEmail(context)
{
	var formContext = context.getFormContext();
	var primaryEmailAttribute = formContext.getAttribute("emailaddress1");
	if(primaryEmailAttribute)
	{
		var primaryEmailValue = primaryEmailAttribute.getValue();
		console.log("got primaryEmailValue: " + primaryEmailValue);
		var subGridEmail = formContext.getControl("sc_emailaddresses");
		subGridEmail.setFilterXml("<filter type='and'><condition attribute='statecode' operator='eq' value='0' /><condition attribute='emailaddress1' operator='like' value='%"+primaryEmailValue+"%' /></filter>");//
		console.log("FXML:" + subGridEmail.getFilterXml());
		subGridEmail.refresh();
	}
}

function FilterPrimaryPhone(context)
{
	var formContext = context.getFormContext();
	var primaryPhoneAttribute = formContext.getAttribute("telephone1");
	if(primaryPhoneAttribute)
	{
		var primaryPhoneValue = primaryPhoneAttribute.getValue();
		console.log("got primaryPhoneValue: " + primaryPhoneValue);
		var subGridPhone = formContext.getControl("sc_phonenumbers");
		subGridPhone.setFilterXml("<filter type='and'><condition attribute='statecode' operator='eq' value='0' /><condition attribute='telephone1' operator='like' value='%"+primaryPhoneValue+"%' /></filter>");//
		console.log("FXML:" + subGridPhone.getFilterXml());
		subGridPhone.refresh();
	}
}