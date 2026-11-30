package com.elvorysa.bridge;

import android.app.Activity;
import android.content.Intent;
import android.os.Bundle;
import com.razorpay.Checkout;
import com.razorpay.PaymentData;
import com.razorpay.PaymentResultWithDataListener;
import org.json.JSONObject;

// Non-exported activity. Only test keys are accepted. No secrets, card data,
// provider error body, or personal information are written to the result.
public final class CheckoutBridgeActivity extends Activity implements PaymentResultWithDataListener {
    private String attempt;
    @Override public void onCreate(Bundle saved) {
        super.onCreate(saved);
        attempt=getIntent().getStringExtra("attempt");
        if(saved!=null){finishUnconfirmed();return;}
        String key=getIntent().getStringExtra("key");
        String order=getIntent().getStringExtra("order");
        long amount=getIntent().getLongExtra("amount",0);
        if(key==null||!key.matches("rzp_test_[A-Za-z0-9]+")||order==null||
            !order.matches("order_[A-Za-z0-9]+")||amount<=0||attempt==null) {
            finishUnconfirmed();return;
        }
        try {
            Checkout.clearUserData(this);
            Checkout checkout=new Checkout();
            checkout.setKeyID(key);
            JSONObject options=new JSONObject();
            options.put("name","ELVORYSA — TEST");
            options.put("order_id",order);
            options.put("amount",amount);
            options.put("currency","INR");
            options.put("remember_customer",false);
            checkout.open(this,options);
        } catch(Exception e){finishUnconfirmed();}
    }
    @Override public void onPaymentSuccess(String paymentId,PaymentData data) {
        if(data==null){finishUnconfirmed();return;}
        try {
            Intent result=new Intent();
            result.putExtra("attempt",attempt);
            result.putExtra("order",data.getOrderId());
            result.putExtra("payment",paymentId);
            result.putExtra("signature",data.getSignature());
            setResult(RESULT_OK,result);
        } catch(Exception e){setResult(RESULT_CANCELED);}
        finally {finish();}
    }
    @Override public void onPaymentError(int code,String message,PaymentData data){finishUnconfirmed();}
    private void finishUnconfirmed(){
        Intent result=new Intent();result.putExtra("attempt",attempt);
        setResult(RESULT_CANCELED,result);finish();
    }
}
