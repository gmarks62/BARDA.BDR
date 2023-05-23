var pcf_tools_652ac3f36e1e4bca82eb3c1dc44e6fad =
/******/ (function(modules) { // webpackBootstrap
/******/ 	// The module cache
/******/ 	var installedModules = {};
/******/
/******/ 	// The require function
/******/ 	function __webpack_require__(moduleId) {
/******/
/******/ 		// Check if module is in cache
/******/ 		if(installedModules[moduleId]) {
/******/ 			return installedModules[moduleId].exports;
/******/ 		}
/******/ 		// Create a new module (and put it into the cache)
/******/ 		var module = installedModules[moduleId] = {
/******/ 			i: moduleId,
/******/ 			l: false,
/******/ 			exports: {}
/******/ 		};
/******/
/******/ 		// Execute the module function
/******/ 		modules[moduleId].call(module.exports, module, module.exports, __webpack_require__);
/******/
/******/ 		// Flag the module as loaded
/******/ 		module.l = true;
/******/
/******/ 		// Return the exports of the module
/******/ 		return module.exports;
/******/ 	}
/******/
/******/
/******/ 	// expose the modules object (__webpack_modules__)
/******/ 	__webpack_require__.m = modules;
/******/
/******/ 	// expose the module cache
/******/ 	__webpack_require__.c = installedModules;
/******/
/******/ 	// define getter function for harmony exports
/******/ 	__webpack_require__.d = function(exports, name, getter) {
/******/ 		if(!__webpack_require__.o(exports, name)) {
/******/ 			Object.defineProperty(exports, name, { enumerable: true, get: getter });
/******/ 		}
/******/ 	};
/******/
/******/ 	// define __esModule on exports
/******/ 	__webpack_require__.r = function(exports) {
/******/ 		if(typeof Symbol !== 'undefined' && Symbol.toStringTag) {
/******/ 			Object.defineProperty(exports, Symbol.toStringTag, { value: 'Module' });
/******/ 		}
/******/ 		Object.defineProperty(exports, '__esModule', { value: true });
/******/ 	};
/******/
/******/ 	// create a fake namespace object
/******/ 	// mode & 1: value is a module id, require it
/******/ 	// mode & 2: merge all properties of value into the ns
/******/ 	// mode & 4: return value when already ns object
/******/ 	// mode & 8|1: behave like require
/******/ 	__webpack_require__.t = function(value, mode) {
/******/ 		if(mode & 1) value = __webpack_require__(value);
/******/ 		if(mode & 8) return value;
/******/ 		if((mode & 4) && typeof value === 'object' && value && value.__esModule) return value;
/******/ 		var ns = Object.create(null);
/******/ 		__webpack_require__.r(ns);
/******/ 		Object.defineProperty(ns, 'default', { enumerable: true, value: value });
/******/ 		if(mode & 2 && typeof value != 'string') for(var key in value) __webpack_require__.d(ns, key, function(key) { return value[key]; }.bind(null, key));
/******/ 		return ns;
/******/ 	};
/******/
/******/ 	// getDefaultExport function for compatibility with non-harmony modules
/******/ 	__webpack_require__.n = function(module) {
/******/ 		var getter = module && module.__esModule ?
/******/ 			function getDefault() { return module['default']; } :
/******/ 			function getModuleExports() { return module; };
/******/ 		__webpack_require__.d(getter, 'a', getter);
/******/ 		return getter;
/******/ 	};
/******/
/******/ 	// Object.prototype.hasOwnProperty.call
/******/ 	__webpack_require__.o = function(object, property) { return Object.prototype.hasOwnProperty.call(object, property); };
/******/
/******/ 	// __webpack_public_path__
/******/ 	__webpack_require__.p = "";
/******/
/******/
/******/ 	// Load entry module and return exports
/******/ 	return __webpack_require__(__webpack_require__.s = "./SimpleText/index.ts");
/******/ })
/************************************************************************/
/******/ ({

/***/ "./SimpleText/index.ts":
/*!*****************************!*\
  !*** ./SimpleText/index.ts ***!
  \*****************************/
/*! no static exports found */
/***/ (function(module, exports, __webpack_require__) {

"use strict";
eval("\n\nObject.defineProperty(exports, \"__esModule\", {\n  value: true\n});\nexports.SimpleTextControl = void 0;\n\nvar SimpleTextControl = function () {\n  function SimpleTextControl() {}\n  /**\r\n   * Used to initialize the control instance. Controls can kick off remote server calls and other initialization actions here.\r\n   * Data-set values are not initialized here, use updateView.\r\n   * @param context The entire property bag available to control via Context Object; It contains values as set up by the customizer mapped to property names defined in the manifest, as well as utility functions.\r\n   * @param notifyOutputChanged A callback method to alert the framework that the control has new outputs ready to be retrieved asynchronously.\r\n   * @param state A piece of data that persists in one session for a single user. Can be set at any point in a controls life cycle by calling 'setControlState' in the Mode interface.\r\n   * @param container If a control is marked control-type='standard', it will receive an empty div element within which it can render its content.\r\n   */\n\n\n  SimpleTextControl.prototype.init = function (context, notifyOutputChanged, state, container) {\n    this._context = context;\n    this._container = container;\n    var strTextToBeDisplayed = \"\";\n    var strSpace = \" \";\n    if (context.parameters.TextPart1.raw != null) strTextToBeDisplayed = strTextToBeDisplayed + context.parameters.TextPart1.raw;\n    if (context.parameters.TextPart2.raw != null) strTextToBeDisplayed = strTextToBeDisplayed.length > 0 ? strSpace + strTextToBeDisplayed + context.parameters.TextPart2.raw : strTextToBeDisplayed + context.parameters.TextPart2.raw;\n    if (context.parameters.TextPart3.raw != null) strTextToBeDisplayed = strTextToBeDisplayed.length > 0 ? strSpace + strTextToBeDisplayed + context.parameters.TextPart3.raw : strTextToBeDisplayed + context.parameters.TextPart3.raw;\n    if (context.parameters.TextPart4.raw != null) strTextToBeDisplayed = strTextToBeDisplayed.length > 0 ? strSpace + strTextToBeDisplayed + context.parameters.TextPart4.raw : strTextToBeDisplayed + context.parameters.TextPart4.raw;\n    if (context.parameters.TextPart5.raw != null) strTextToBeDisplayed = strTextToBeDisplayed.length > 0 ? strSpace + strTextToBeDisplayed + context.parameters.TextPart5.raw : strTextToBeDisplayed + context.parameters.TextPart5.raw;\n    if (context.parameters.TextPart6.raw != null) strTextToBeDisplayed = strTextToBeDisplayed.length > 0 ? strSpace + strTextToBeDisplayed + context.parameters.TextPart6.raw : strTextToBeDisplayed + context.parameters.TextPart6.raw;\n    if (context.parameters.TextPart7.raw != null) strTextToBeDisplayed = strTextToBeDisplayed.length > 0 ? strSpace + strTextToBeDisplayed + context.parameters.TextPart7.raw : strTextToBeDisplayed + context.parameters.TextPart7.raw;\n    if (context.parameters.TextPart8.raw != null) strTextToBeDisplayed = strTextToBeDisplayed.length > 0 ? strSpace + strTextToBeDisplayed + context.parameters.TextPart8.raw : strTextToBeDisplayed + context.parameters.TextPart8.raw;\n    if (context.parameters.TextPart9.raw != null) strTextToBeDisplayed = strTextToBeDisplayed.length > 0 ? strSpace + strTextToBeDisplayed + context.parameters.TextPart9.raw : strTextToBeDisplayed + context.parameters.TextPart9.raw;\n    if (context.parameters.TextPart10.raw != null) strTextToBeDisplayed = strTextToBeDisplayed.length > 0 ? strSpace + strTextToBeDisplayed + context.parameters.TextPart10.raw : strTextToBeDisplayed + context.parameters.TextPart10.raw;\n    var parentDiv = document.createElement(\"div\");\n    if (context.parameters.ContainerStyle.raw != null) parentDiv.setAttribute(\"style\", context.parameters.ContainerStyle.raw);\n    var textSpan = document.createElement(\"span\");\n    textSpan.innerHTML = strTextToBeDisplayed;\n    if (context.parameters.TextStyle.raw != null) textSpan.setAttribute(\"style\", context.parameters.TextStyle.raw);\n    parentDiv.appendChild(textSpan);\n    container.appendChild(parentDiv);\n  };\n  /**\r\n   * Called when any value in the property bag has changed. This includes field values, data-sets, global values such as container height and width, offline status, control metadata values such as label, visible, etc.\r\n   * @param context The entire property bag available to control via Context Object; It contains values as set up by the customizer mapped to names defined in the manifest, as well as utility functions\r\n   */\n\n\n  SimpleTextControl.prototype.updateView = function (context) {// Add code to update control view\n  };\n  /**\r\n   * It is called by the framework prior to a control receiving new data.\r\n   * @returns an object based on nomenclature defined in manifest, expecting object[s] for property marked as “bound” or “output”\r\n   */\n\n\n  SimpleTextControl.prototype.getOutputs = function () {\n    return {};\n  };\n  /**\r\n   * Called when the control is to be removed from the DOM tree. Controls should use this call for cleanup.\r\n   * i.e. cancelling any pending remote calls, removing listeners, etc.\r\n   */\n\n\n  SimpleTextControl.prototype.destroy = function () {// Add code to cleanup control if necessary\n  };\n\n  return SimpleTextControl;\n}();\n\nexports.SimpleTextControl = SimpleTextControl;\n\n//# sourceURL=webpack://pcf_tools_652ac3f36e1e4bca82eb3c1dc44e6fad/./SimpleText/index.ts?");

/***/ })

/******/ });
if (window.ComponentFramework && window.ComponentFramework.registerControl) {
	ComponentFramework.registerControl('KokulanPCFControls.SimpleTextControl', pcf_tools_652ac3f36e1e4bca82eb3c1dc44e6fad.SimpleTextControl);
} else {
	var KokulanPCFControls = KokulanPCFControls || {};
	KokulanPCFControls.SimpleTextControl = pcf_tools_652ac3f36e1e4bca82eb3c1dc44e6fad.SimpleTextControl;
	pcf_tools_652ac3f36e1e4bca82eb3c1dc44e6fad = undefined;
}