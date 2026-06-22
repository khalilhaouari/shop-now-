package com.ecommerce.productservice.config;

import org.springframework.amqp.core.*;
import org.springframework.amqp.rabbit.connection.ConnectionFactory;
import org.springframework.amqp.rabbit.core.RabbitTemplate;
import org.springframework.amqp.support.converter.Jackson2JsonMessageConverter;
import org.springframework.amqp.support.converter.MessageConverter;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;

@Configuration
public class RabbitMQConfig {

    public static final String ORDER_EXCHANGE   = "order.exchange";
    public static final String ORDER_QUEUE      = "order.created.queue";
    public static final String ORDER_ROUTING_KEY = "order.created";

    public static final String STOCK_ALERT_EXCHANGE    = "stock.exchange";
    public static final String STOCK_ALERT_QUEUE       = "stock.alert.queue";
    public static final String STOCK_ALERT_ROUTING_KEY = "stock.alert";

    @Bean
    public TopicExchange orderExchange() {
        return new TopicExchange(ORDER_EXCHANGE);
    }

    @Bean
    public Queue orderCreatedQueue() {
        return QueueBuilder.durable(ORDER_QUEUE).build();
    }

    @Bean
    public Binding orderBinding(Queue orderCreatedQueue, TopicExchange orderExchange) {
        return BindingBuilder.bind(orderCreatedQueue).to(orderExchange).with(ORDER_ROUTING_KEY);
    }

    @Bean
    public TopicExchange stockExchange() {
        return new TopicExchange(STOCK_ALERT_EXCHANGE);
    }

    @Bean
    public Queue stockAlertQueue() {
        return QueueBuilder.durable(STOCK_ALERT_QUEUE).build();
    }

    @Bean
    public Binding stockBinding(Queue stockAlertQueue, TopicExchange stockExchange) {
        return BindingBuilder.bind(stockAlertQueue).to(stockExchange).with(STOCK_ALERT_ROUTING_KEY);
    }

    @Bean
    public MessageConverter jsonMessageConverter() {
        return new Jackson2JsonMessageConverter();
    }

    @Bean
    public RabbitTemplate rabbitTemplate(ConnectionFactory connectionFactory) {
        RabbitTemplate template = new RabbitTemplate(connectionFactory);
        template.setMessageConverter(jsonMessageConverter());
        return template;
    }
}
