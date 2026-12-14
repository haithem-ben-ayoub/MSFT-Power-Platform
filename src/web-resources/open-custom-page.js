/*
 * Opens a Custom Page as a centred dialog from a model-driven app command and,
 * optionally, refreshes a sub-grid of the calling form when the dialog closes.
 *
 * Register this file as a JavaScript web resource and call
 * Sample.CustomPage.openAsDialog from a command (command designer or ribbon):
 *
 *   Function name : Sample.CustomPage.openAsDialog
 *   Parameter 1   : PrimaryControl
 *   Parameter 2   : String  - Custom Page logical name, e.g. "sample_documentupload_xxxxx"
 *   Parameter 3   : String  - Dialog title
 *   Parameter 4   : String  - (optional) name of a sub-grid control to refresh on close
 *
 * The Custom Page receives the current record through Param("recordId") and
 * Param("entityName").
 *
 * Status: Utility. Derived from form scripts used in projects; not covered by
 * automated tests (it depends on the Xrm client API at runtime).
 */
var Sample = window.Sample || {};
Sample.CustomPage = Sample.CustomPage || {};

(function (ns) {
  "use strict";

  var DIALOG_WIDTH_PERCENT = 50;

  /** Removes the braces Dataverse adds around GUIDs returned by getId(). */
  function normaliseId(id) {
    return (id || "").replace(/[{}]/g, "").toLowerCase();
  }

  /**
   * @param {Xrm.FormContext} primaryControl form context passed by the command
   * @param {string} customPageName logical name of the Custom Page
   * @param {string} title dialog title
   * @param {string} [subgridToRefresh] sub-grid control to refresh when the dialog closes
   * @returns {Promise<void>}
   */
  ns.openAsDialog = function (primaryControl, customPageName, title, subgridToRefresh) {
    var formContext = primaryControl;
    var entity = formContext.data.entity;
    var recordId = normaliseId(entity.getId());

    if (!recordId) {
      // The page needs a saved record to work with.
      return Xrm.Navigation.openAlertDialog({ text: "Save the record before opening this page." });
    }

    var pageInput = {
      pageType: "custom",
      name: customPageName,
      entityName: entity.getEntityName(),
      recordId: recordId,
    };

    var navigationOptions = {
      target: 2, // dialog
      position: 1, // centred
      width: { value: DIALOG_WIDTH_PERCENT, unit: "%" },
      title: title,
    };

    return Xrm.Navigation.navigateTo(pageInput, navigationOptions).then(
      function onClose() {
        if (!subgridToRefresh) {
          return;
        }
        var grid = formContext.getControl(subgridToRefresh);
        if (grid) {
          grid.refresh();
        }
      },
      function onError(error) {
        return Xrm.Navigation.openErrorDialog({
          message: (error && error.message) || "The page could not be opened.",
        });
      }
    );
  };
})(Sample.CustomPage);
