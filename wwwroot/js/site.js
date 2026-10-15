// Page behavior for the publish form.

var samplePayload = JSON.stringify({
    OrderId: 'ord-12345',
    Items: [{ Sku: 'ABC-1', Quantity: 2 }],
    Total: 42.5,
    Customer: { Id: 7, Name: 'Jane Doe' }
}, null, 2);

$(function () {
    // Message type → payload skeletons rendered by the server.
    var skeletons = {};
    var skeletonEl = document.getElementById('message-type-skeletons');
    if (skeletonEl) {
        try {
            skeletons = JSON.parse(skeletonEl.textContent);
        } catch (e) {
            skeletons = {};
        }
    }

    $('#MessageTypeClass').on('change', function () {
        var skeleton = skeletons[$(this).val()];
        if (skeleton) {
            $('#Payload').val(skeleton);
        }
    });

    // Headers: dynamic rows cloned from the <template>.
    $('#add-header').on('click', function () {
        $('#headers-rows').append($('#header-row-template').html());
    });
    $('#headers-table').on('click', '.row-remove', function () {
        $(this).closest('tr').remove();
    });

    // Payload helpers.
    $('#format-json').on('click', function () {
        var raw = $('#Payload').val();
        if (!raw.trim()) {
            return;
        }
        try {
            $('#Payload').val(JSON.stringify(JSON.parse(raw), null, 2));
        } catch (e) {
            alert('Payload is not valid JSON:\n' + e.message);
        }
    });
    $('#insert-sample').on('click', function () {
        // Prefer the selected message type's skeleton over the generic sample.
        $('#Payload').val(skeletons[$('#MessageTypeClass').val()] || samplePayload);
    });

    // UUID generators for message_id / correlation_id.
    $('.gen-uuid').on('click', function () {
        $('#' + $(this).data('target')).val(crypto.randomUUID());
    });

    // Timestamp: manual input only when "now" is unchecked.
    function updateTimestamp() {
        $('#TimestampManual').prop('disabled', $('#TimestampNow').is(':checked'));
    }
    $('#TimestampNow').on('change', updateTimestamp);
    updateTimestamp();
});
