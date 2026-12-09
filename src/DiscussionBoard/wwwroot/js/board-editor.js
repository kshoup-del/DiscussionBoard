(() => {
    // Keep the original textarea usable if the editor script fails to load.
    if (typeof Quill === "undefined") return;

    // Each reply form gets its own editor so typing in one reply only updates that form.
    document.querySelectorAll("textarea[data-rich-editor]").forEach(field => {
        const form = field.form;
        if (!form) return;
        const host = document.createElement("div");
        field.before(host);
        const editor = new Quill(host, {
            theme: "snow",
            formats: ["bold", "italic", "list", "link"],
            modules: {
                toolbar: [["bold", "italic"], [{ list: "ordered" }, { list: "bullet" }], ["link"]]
            }
        });
        // Server supplies only sanitized HTML in this Razor-encoded attribute.
        const initialHtml = field.dataset.initialHtml;
        if (initialHtml) {
            editor.setContents(editor.clipboard.convert({ html: initialHtml, text: "" }), "silent");
        } else {
            // Legacy posts can contain literal angle brackets. Load them through Quill’s text API.
            editor.setText(field.value, "silent");
        }

        // Give the editable area the original label and move focus there when the label is clicked.
        editor.root.setAttribute("role", "textbox");
        editor.root.setAttribute("aria-multiline", "true");
        const label = field.labels?.[0];
        editor.root.setAttribute("aria-label", label?.textContent.trim() || "Content");
        label?.addEventListener("click", event => {
            event.preventDefault();
            editor.focus();
        });

        // Razor binds this hidden input to RichHtml. The original textarea still submits Content.
        const htmlField = document.createElement("input");
        htmlField.type = "hidden";
        htmlField.name = field.dataset.richEditor;
        field.after(htmlField);
        field.hidden = true;
        field.required = false;

        function sync() {
            // Quill adds a final newline even in an empty editor. Remove that one newline from the plain text.
            field.value = editor.getText().replace(/\n$/, "");
            htmlField.value = editor.getSemanticHTML();
        }
        editor.on("text-change", sync);
        form.addEventListener("submit", sync);
        sync();
    });
})();
