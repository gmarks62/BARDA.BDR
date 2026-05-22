var WildcardSearch = (function() {
    
    // Private method to add wildcard prefix
    function AddSearchWildcard(parent) {
        var queryInput = parent.find("input.query");
        var queryInputValue = queryInput.val();
        if (!!queryInputValue && !queryInputValue.startsWith("*")) {
            $(queryInput).val("*" + queryInputValue);
        }
    }
    
    // Private method to clear wildcard prefix
    function ClearWildcardSearch(parent) {
        var queryInput = parent.find("input.query");
        var queryInputValue = queryInput.val();
        
        if (!!queryInputValue && queryInputValue.startsWith("*")) {
            queryInput.val(queryInputValue.substring(1, queryInputValue.length));
        }
    }
    
    // Private method to clear search tooltip
    function ClearSearchTooltip(parent) {
        var queryInput = parent.find("input.query");
        queryInput.attr("aria-label", "");
        queryInput.attr("data-original-title", "");
    }
    
    // Private method to bind event handler first in queue
    function BindFirst(eventName, eventHandler) {
        var elem, handlers, i, _len;
        this.bind(eventName, eventHandler);
        for (i = 0, _len = this.length; i < _len; i++) {
            elem = this[i];
            if (!!elem.tagName && elem.tagName == "BUTTON") {
                handlers = $._data(elem).events[eventName.split('.')[0]];
                handlers.unshift(handlers.pop());
            }
        }
    }
    
    // Initialize jQuery extension once
    $.fn.bindFirst = BindFirst;
    
    // Public API
    return {
        Init: function(elementIdentifier) {
            let parent = $(elementIdentifier);
            var searchButton = parent.find('.entitylist-search > div.input-group-btn > button');
            searchButton.bindFirst("click", () => AddSearchWildcard(parent));
            searchButton.on("click", () => ClearWildcardSearch(parent));
            ClearSearchTooltip(parent);
        }
    };
})();