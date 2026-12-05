/// <reference path="typescript-ref/references.ts" />
module Roadkill.Web
{
	/**
	Setup for all pages.
	*/
	/**
	Anti-forgery token (rendered in a meta tag of every page): sent as a header with every AJAX POST.
	*/
	$.ajaxPrefilter(function (options, originalOptions, jqXHR)
	{
		var type = (options.type || "GET").toUpperCase();
		if (type !== "GET" && type !== "HEAD")
			jqXHR.setRequestHeader("RequestVerificationToken", Setup.getRequestVerificationToken());
	});

	$(document).ready(function ()
	{
		Setup.configureBinds();

		toastr.options = {
		  "debug": false,
		  "positionClass": "toast-top-right",
		  "onclick": null,
		  "fadeIn": 300,
		  "fadeOut": 1000,
		  "timeOut": 5000,
		  "extendedTimeOut": 1000
		}
	});

	/**
	Event bindings and handlers for all pages.
	*/
	export class Setup 
	{
		public static configureBinds()
		{
			this.hideTemporaryAlerts();
			this.bindInfoButton();
			this.bindTimeAgo();
			this.bindPostLinks();
		}

		public static getRequestVerificationToken() : string
		{
			return $("meta[name='request-verification-token']").attr("content") || "";
		}

		/**
		Links with a data-post attribute (delete, revert...) are sent as a POST with the anti-forgery token, as they change data.
		The handler is delegated to the document, so it runs after the .confirm handler, which cancels the first click.
		*/
		public static bindPostLinks()
		{
			$(document).on("click", "a[data-post]", function (e)
			{
				e.preventDefault();
				var form = $("<form method='post'></form>").attr("action", $(this).attr("href"));
				$("<input type='hidden' name='__RequestVerificationToken' />").val(Setup.getRequestVerificationToken()).appendTo(form);
				form.appendTo("body").submit();
			});
		}

		public static hideTemporaryAlerts()
		{
			// Any alert warnings and success that should dissapear after 5 seconds
			$(".alert-temporary").each(function ()
			{
				var item = $(this);
				setTimeout(function () {
					item.fadeOut();
				}, 5000);
			});
		}

		public static bindTimeAgo()
		{
			// Friendly times, in the page's language (the theme sets <html lang> from the UI culture)
			if (document.documentElement.lang === "cs")
			{
				$.extend((<any>$).timeago.settings.strings, {
					prefixAgo: "před",
					prefixFromNow: "za",
					suffixAgo: null,
					suffixFromNow: null,
					seconds: "méně než minutou",
					minute: "minutou",
					minutes: "%d minutami",
					hour: "hodinou",
					hours: "%d hodinami",
					day: "dnem",
					days: "%d dny",
					month: "měsícem",
					months: "%d měsíci",
					year: "rokem",
					years: "%d lety"
				});
			}

			$("#lastmodified-on").timeago();
			$("#historytable .editedon").timeago();
		}

		public static bindInfoButton()
		{
			// Bind the info icon on each page
			$("#pageinfo-button").click(function ()
			{
				Dialogs.openModal("#pageinformation");
			});
		}

		/**
		Sets all links with the .confirm class so they have to click confirm to 
		delete or the link is cancelled.
		*/
		public static bindConfirmDelete()
		{
			$("a.confirm").click(function ()
			{
				var button;
				var value;
				var text;
				button = $(this);

				if (!button.hasClass("jqConfirm"))
				{
					value = button.val();
					text = button.text();

					button.val(ROADKILL_LINK_CONFIRM);
					button.text(ROADKILL_LINK_CONFIRM);
					button.addClass("jqConfirm btn-danger");

					var handler = function() : boolean
					{
						button.removeClass("jqConfirm");
						button.removeClass("btn-danger");
						button.val(value);
						button.text(text);
						button.unbind("click.jqConfirmHandler");
						return true;
					};
					button.bind("click.jqConfirmHandler", handler);

					setTimeout(function () { handler(); }, 3000);

					return false;
				}
			});
		}
	}
}