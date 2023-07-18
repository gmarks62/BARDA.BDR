function smeassignment_OnLoad(context)
{
    
    var formContext = context.getFormContext();
    
    //add event to validate unit on change
    if(formContext.getAttribute("ownerid") != null)
    {
        formContext.getAttribute("ownerid").setValue(null);
    }
    
}