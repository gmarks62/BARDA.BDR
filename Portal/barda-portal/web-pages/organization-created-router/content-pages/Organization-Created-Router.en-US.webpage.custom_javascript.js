function getUrlParameter(sParam) {
    var sPageURL = window.location.search.substring(1),
        sURLVariables = sPageURL.split('&'),
        sParameterName,
        i;

    for (i = 0; i < sURLVariables.length; i++) {
        sParameterName = sURLVariables[i].split('=');

        if (sParameterName[0] === sParam) {
            return sParameterName[1] === undefined ? true : decodeURIComponent(sParameterName[1]);
        }
    }
}



var source = getUrlParameter("source");
var org = getUrlParameter("org");
var id = getUrlParameter("id");

var m1 = Math.random();
var m2 = Math.random();
var m3 = Math.random();
var m4 = Math.random();
var id1 = btoa(m1) + btoa(m2) + btoa(m3) + btoa(m4);
var id2 = btoa(m4) + btoa(m3) + btoa(m2) + btoa(m1);
var query = '?ID=' + btoa(id1) + "&REC=" + id + "&R=" + btoa(id2);


if(source.indexOf("abstract") > -1)
{
    window.location.href = "{{ sitemarkers['Abstract'].url }}" + query + "&org=" + org;
}
else if(source.indexOf("whitepaper") > -1)
{
    window.location.href = "{{ sitemarkers['WhitePaper'].url }}" + query + "&org=" + org;
}
else if(source.indexOf("baa-full-proposal") > -1)
{
    window.location.href = "{{ sitemarkers['FullBAA'].url }}" + query + "&org=" + org;
}

